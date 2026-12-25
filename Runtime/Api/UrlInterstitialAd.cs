using System;
using System.Collections.Generic;
using System.Threading;
using Frogobox.UrlAds.Bridge;
using Frogobox.UrlAds.Engine;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// AdMob-like interstitial ad controller with <c>Load()</c> -&gt; <c>IsReady</c> -&gt; <c>Show()</c> lifecycle.
    /// When running on Android with the native <c>frogo-url-ads-android</c> AAR installed, delegates
    /// presentation to <see cref="AndroidUrlAdsBridge"/> for full native WebView/Playable/TikTok parity.
    /// Otherwise runs the pure-Unity cross-platform pipeline.
    /// </summary>
    public sealed class UrlInterstitialAd
    {
        private readonly object _lifecycleLock = new object();
        private PreparedAd _preparedAd;
        private readonly List<IUrlInterstitialLoadCallback> _pendingLoadCallbacks = new List<IUrlInterstitialLoadCallback>();
        private bool _loading;
        private int _destroyed;
        private bool _nativeDelegated;

        public bool IsReady
        {
            get
            {
                if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1) return false;
                if (_nativeDelegated)
                {
                    IPlatformInterstitialBridge bridge = UrlAdsRuntime.PlatformBridge;
                    return bridge != null && bridge.IsReady;
                }
                return Interlocked.CompareExchange(ref _preparedAd, null, null) != null;
            }
        }

        /// <summary>
        /// Loads the next ad. A call made while a load is already running joins it, and its
        /// <paramref name="callback"/> receives the same result.
        /// </summary>
        public void Load(IUrlInterstitialLoadCallback callback = null)
        {
            if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1) return;

            IPlatformInterstitialBridge bridge = UrlAdsRuntime.PlatformBridge;
            if (bridge != null && bridge.HandlesInitialization)
            {
                _nativeDelegated = true;
                bridge.Load(callback);
                return;
            }

            // Join before validating: sources or caps may have changed since the running load began.
            lock (_lifecycleLock)
            {
                if (_loading)
                {
                    if (callback != null) _pendingLoadCallbacks.Add(callback);
                    return;
                }
            }

            UrlAdsRuntime.RuntimeState runtimeState = UrlAdsRuntime.CurrentState();
            if (runtimeState == null)
            {
                DispatchLoadFailure(
                    callback,
                    new UrlAdError(
                        UrlAdErrorCode.NotInitialized,
                        "UrlAdsSdk.Initialize() must be called before Load()"));
                return;
            }

            UrlAdsConfig config = runtimeState.Config;
            FrequencyCapManager.CheckResult capCheck = UrlAdsRuntime.FrequencyCapManager.CheckEligibility(config);
            if (!capCheck.IsAllowed)
            {
                DispatchLoadFailure(
                    callback,
                    new UrlAdError(UrlAdErrorCode.FrequencyCapped, capCheck.Reason));
                return;
            }

            IList<UrlAdItem> sanitizedPool = runtimeState.SanitizedPool;
            if (sanitizedPool.Count == 0)
            {
                DispatchLoadFailure(
                    callback,
                    new UrlAdError(
                        UrlAdErrorCode.EmptyOrInvalidSources,
                        "No valid ad URLs available after security sanitization"));
                return;
            }

            lock (_lifecycleLock)
            {
                if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1) return;
                if (callback != null) _pendingLoadCallbacks.Add(callback);
                if (_loading) return;
                _loading = true;
                Interlocked.Exchange(ref _preparedAd, null);
            }

            FallbackLoadCoordinator coordinator = new FallbackLoadCoordinator(
                UrlAdsRuntime.RotationEngine,
                UrlAdsRuntime.PreflightProber,
                UrlAdsRuntime.HostResolver);

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    LoadOutcome outcome = coordinator.ExecuteLoad(
                        sanitizedPool,
                        config,
                        delegate { return Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1; });

                    if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1) return;

                    if (outcome.Kind == LoadOutcomeKind.Loaded)
                    {
                        Interlocked.Exchange(ref _preparedAd, outcome.PreparedAd);
                        if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1)
                        {
                            Interlocked.Exchange(ref _preparedAd, null);
                            return;
                        }
                        if (outcome.PreparedAd.ResolvedContentType == AdContentType.AffiliateCard)
                        {
                            PrefetchAffiliateMetadataAsync(outcome.PreparedAd, config);
                        }
                        FinishLoad(delegate(IUrlInterstitialLoadCallback cb)
                        {
                            cb.OnAdLoaded(outcome.PreparedAd.AdItem);
                        });
                    }
                    else if (outcome.Kind == LoadOutcomeKind.Failed)
                    {
                        FinishLoad(delegate(IUrlInterstitialLoadCallback cb)
                        {
                            cb.OnAdFailedToLoad(outcome.Error);
                        });
                    }
                }
                catch (Exception ex)
                {
                    UrlAdError error = new UrlAdError(
                        UrlAdErrorCode.WebRenderError,
                        "Ad load failed unexpectedly: " + ex.Message,
                        ex);
                    FinishLoad(delegate(IUrlInterstitialLoadCallback cb)
                    {
                        cb.OnAdFailedToLoad(error);
                    });
                }
            });
        }

        public void Show(IUrlInterstitialShowCallback callback = null)
        {
            if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1)
            {
                DispatchShowError(
                    callback,
                    null,
                    new UrlAdError(UrlAdErrorCode.AdNotReady, "UrlInterstitialAd has been destroyed"));
                return;
            }

            if (_nativeDelegated)
            {
                IPlatformInterstitialBridge nativeBridge = UrlAdsRuntime.PlatformBridge;
                if (nativeBridge == null)
                {
                    DispatchShowError(
                        callback,
                        null,
                        new UrlAdError(UrlAdErrorCode.NotInitialized, "Platform bridge is unavailable"));
                    return;
                }
                nativeBridge.Show(null, callback);
                return;
            }

            if (!UrlAdsRuntime.IsInitialized())
            {
                DispatchShowError(
                    callback,
                    null,
                    new UrlAdError(
                        UrlAdErrorCode.NotInitialized,
                        "UrlAdsSdk.Initialize() must be called before Show()"));
                return;
            }

            if (UrlAdsRuntime.SessionRegistry.IsShowing)
            {
                PreparedAd existing = Interlocked.CompareExchange(ref _preparedAd, null, null);
                DispatchShowError(
                    callback,
                    existing != null ? existing.AdItem : null,
                    new UrlAdError(
                        UrlAdErrorCode.AlreadyShowing,
                        "Another interstitial ad is currently being displayed"));
                return;
            }

            UrlAdsConfig config = UrlAdsRuntime.CurrentConfig();
            if (config == null)
            {
                DispatchShowError(
                    callback,
                    null,
                    new UrlAdError(UrlAdErrorCode.NotInitialized, "UrlAdsSdk configuration is unavailable"));
                return;
            }

            FrequencyCapManager.CheckResult capCheck = UrlAdsRuntime.FrequencyCapManager.CheckEligibility(config);
            if (!capCheck.IsAllowed)
            {
                PreparedAd existing = Interlocked.CompareExchange(ref _preparedAd, null, null);
                DispatchShowError(
                    callback,
                    existing != null ? existing.AdItem : null,
                    new UrlAdError(UrlAdErrorCode.FrequencyCapped, capCheck.Reason));
                return;
            }

            PreparedAd prepared = Interlocked.Exchange(ref _preparedAd, null);
            if (prepared == null)
            {
                DispatchShowError(
                    callback,
                    null,
                    new UrlAdError(
                        UrlAdErrorCode.AdNotReady,
                        "Interstitial ad is not ready; call Load() first"));
                return;
            }

            if (!UrlAdsRuntime.SessionRegistry.TryAcquireDisplay())
            {
                if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 0)
                {
                    Interlocked.CompareExchange(ref _preparedAd, prepared, null);
                }
                DispatchShowError(
                    callback,
                    prepared.AdItem,
                    new UrlAdError(
                        UrlAdErrorCode.AlreadyShowing,
                        "Another interstitial ad is currently being displayed"));
                return;
            }

            InterstitialSession session = UrlAdsRuntime.SessionRegistry.Register(
                adItem: prepared.AdItem,
                resolvedUrl: prepared.ResolvedUrl,
                resolvedContentType: prepared.ResolvedContentType,
                configSnapshot: config,
                showCallback: callback,
                onShowedInternal: delegate { UrlAdsRuntime.FrequencyCapManager.RecordImpression(); },
                onDismissedInternal: delegate { UrlAdsRuntime.FrequencyCapManager.RecordDismissal(); });

            IPlatformInterstitialBridge bridge = UrlAdsRuntime.PlatformBridge;
            if (bridge == null)
            {
                UrlAdsRuntime.SessionRegistry.Remove(session.Token);
                UrlAdsRuntime.SessionRegistry.ReleaseDisplay();
                DispatchShowError(
                    callback,
                    prepared.AdItem,
                    new UrlAdError(UrlAdErrorCode.WebRenderError, "No interstitial presentation bridge configured"));
                return;
            }

            try
            {
                bridge.Show(session, callback);
            }
            catch (Exception ex)
            {
                UrlAdsRuntime.SessionRegistry.Remove(session.Token);
                UrlAdsRuntime.SessionRegistry.ReleaseDisplay();
                DispatchShowError(
                    callback,
                    prepared.AdItem,
                    new UrlAdError(
                        UrlAdErrorCode.WebRenderError,
                        "Failed to display interstitial: " + ex.Message,
                        ex));
            }
        }

        /// <summary>Cancels any in-flight load and clears prepared ad state.</summary>
        public void Destroy()
        {
            lock (_lifecycleLock)
            {
                Interlocked.Exchange(ref _destroyed, 1);
                _loading = false;
                _pendingLoadCallbacks.Clear();
                Interlocked.Exchange(ref _preparedAd, null);
            }

            if (_nativeDelegated)
            {
                IPlatformInterstitialBridge bridge = UrlAdsRuntime.PlatformBridge;
                if (bridge != null) bridge.Destroy();
            }
        }

        private void PrefetchAffiliateMetadataAsync(PreparedAd preparedAd, UrlAdsConfig config)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 1) return;
                    AffiliateMetadata meta = preparedAd.AdItem.Affiliate;
                    string explicitImage = (meta != null && !string.IsNullOrWhiteSpace(meta.ImageUrl)) ? meta.ImageUrl : null;
                    AffiliatePlatform detectedPlatform = meta != null
                        ? meta.Platform
                        : AffiliatePlatformInfo.Detect(preparedAd.ResolvedUrl);

                    bool shouldFetchOg = explicitImage == null
                        || detectedPlatform == AffiliatePlatform.PlayStore
                        || detectedPlatform.IsSocialOrCreator();

                    if (!shouldFetchOg) return;

                    List<string> candidates = new List<string>(2);
                    if (meta != null && !string.IsNullOrWhiteSpace(meta.ProductPageUrl))
                    {
                        candidates.Add(meta.ProductPageUrl);
                    }
                    candidates.Add(preparedAd.ResolvedUrl);
                    OpenGraphMetadataFetcher.FetchBest(candidates, config);
                }
                catch
                {
                    // Prefetch is best-effort and never breaks ad readiness
                }
            });
        }

        private void FinishLoad(Action<IUrlInterstitialLoadCallback> notify)
        {
            List<IUrlInterstitialLoadCallback> callbacks;
            lock (_lifecycleLock)
            {
                _loading = false;
                callbacks = new List<IUrlInterstitialLoadCallback>(_pendingLoadCallbacks);
                _pendingLoadCallbacks.Clear();
            }
            if (callbacks.Count == 0) return;

            MainThreadDispatcher.Post(delegate
            {
                for (int i = 0; i < callbacks.Count; i++)
                {
                    if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 0)
                    {
                        notify(callbacks[i]);
                    }
                }
            });
        }

        private void DispatchLoadFailure(IUrlInterstitialLoadCallback callback, UrlAdError error)
        {
            if (callback == null) return;
            MainThreadDispatcher.Post(delegate
            {
                if (Interlocked.CompareExchange(ref _destroyed, 0, 0) == 0)
                {
                    callback.OnAdFailedToLoad(error);
                }
            });
        }

        private static void DispatchShowError(IUrlInterstitialShowCallback callback, UrlAdItem adItem, UrlAdError error)
        {
            if (callback == null) return;
            MainThreadDispatcher.Post(delegate
            {
                callback.OnAdError(adItem, error);
            });
        }
    }
}
