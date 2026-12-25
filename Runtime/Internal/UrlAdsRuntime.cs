using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Frogobox.UrlAds.Bridge;
using Frogobox.UrlAds.Engine;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;

namespace Frogobox.UrlAds.Internal
{
    /// <summary>
    /// Internal process-wide runtime container owned by <see cref="Api.UrlAdsSdk"/>.
    /// Exposes atomic config/pool snapshots and pluggable platform bridge hooks.
    /// </summary>
    public static class UrlAdsRuntime
    {
        public sealed class RuntimeState
        {
            public UrlAdsConfig Config { get; private set; }
            public ReadOnlyCollection<UrlAdItem> SanitizedPool { get; private set; }

            public RuntimeState(UrlAdsConfig config, IList<UrlAdItem> sanitizedPool)
            {
                Config = config;
                SanitizedPool = new ReadOnlyCollection<UrlAdItem>(sanitizedPool ?? new UrlAdItem[0]);
            }
        }

        private static readonly object StateLock = new object();
        private static RuntimeState _state;

        public static readonly AdRotationEngine RotationEngine = new AdRotationEngine();
        public static readonly FrequencyCapManager FrequencyCapManager = new FrequencyCapManager(SystemElapsedClock.Instance);
        public static readonly InterstitialSessionRegistry SessionRegistry = new InterstitialSessionRegistry(SystemElapsedClock.Instance);

        public static volatile IUrlPreflightProber PreflightProber = new HttpPreflightProber(SystemElapsedClock.Instance);
        public static volatile IHostResolver HostResolver = DnsHostResolver.Instance;
        public static volatile IPlatformInterstitialBridge PlatformBridge;

        public static void Initialize(UrlAdsConfig config, bool useNativeAndroidBridge = true)
        {
            if (config == null)
            {
                config = new UrlAdsConfig.Builder().Build();
            }

            List<UrlAdItem> sanitized;
            lock (StateLock)
            {
                UrlAdsLogger.Enabled = config.EnableDebugLogging;
                sanitized = UrlSanitizer.SanitizeItems(config.AdSources, config);
                Interlocked.Exchange(ref _state, new RuntimeState(config, sanitized));
                RotationEngine.Reset();
                OpenGraphMetadataFetcher.ClearCache();

                if (PlatformBridge == null)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    if (useNativeAndroidBridge && AndroidUrlAdsBridge.IsNativeAarAvailable())
                    {
                        PlatformBridge = new AndroidUrlAdsBridge();
                    }
                    else
                    {
                        PlatformBridge = new UnityFallbackInterstitialBridge();
                    }
#else
                    PlatformBridge = new UnityFallbackInterstitialBridge();
#endif
                }
            }

            IPlatformInterstitialBridge bridge = PlatformBridge;
            if (bridge != null && bridge.HandlesInitialization)
            {
                bridge.Initialize(config);
            }

            UrlAdsLogger.Debug(
                "UrlAdsSdk initialized: " + sanitized.Count + "/" + config.AdSources.Count
                + " valid sources, strategy=" + config.RotationStrategy
                + ", delay=" + config.DefaultCloseDelaySeconds + "s, allowHttp=" + config.AllowHttp);
        }

        public static bool IsInitialized()
        {
            return Interlocked.CompareExchange(ref _state, null, null) != null;
        }

        public static RuntimeState CurrentState()
        {
            return Interlocked.CompareExchange(ref _state, null, null);
        }

        public static UrlAdsConfig CurrentConfig()
        {
            RuntimeState state = CurrentState();
            return state != null ? state.Config : null;
        }

        public static ReadOnlyCollection<UrlAdItem> CurrentSanitizedPool()
        {
            RuntimeState state = CurrentState();
            return state != null ? state.SanitizedPool : new ReadOnlyCollection<UrlAdItem>(new UrlAdItem[0]);
        }

        public static void UpdateSources(IEnumerable<UrlAdItem> items)
        {
            int sanitizedCount;
            int totalCount = 0;
            List<UrlAdItem> inputList = new List<UrlAdItem>();
            if (items != null)
            {
                foreach (UrlAdItem item in items)
                {
                    inputList.Add(item);
                }
                totalCount = inputList.Count;
            }

            IPlatformInterstitialBridge bridge;
            lock (StateLock)
            {
                RuntimeState current = _state;
                if (current == null) return;
                List<UrlAdItem> sanitized = UrlSanitizer.SanitizeItems(inputList, current.Config);
                Interlocked.Exchange(ref _state, new RuntimeState(current.Config, sanitized));
                RotationEngine.Reset();
                sanitizedCount = sanitized.Count;
                bridge = PlatformBridge;
            }

            if (bridge != null && bridge.HandlesInitialization)
            {
                bridge.UpdateSources(inputList);
            }

            UrlAdsLogger.Debug("Updated ad sources: " + sanitizedCount + "/" + totalCount + " valid");
        }

        public static void ResetSessionFrequencyCap()
        {
            FrequencyCapManager.Reset();
            IPlatformInterstitialBridge bridge = PlatformBridge;
            if (bridge != null && bridge.HandlesInitialization)
            {
                bridge.ResetSessionFrequencyCap();
            }
        }

        public static void ResetForTesting()
        {
            lock (StateLock)
            {
                Interlocked.Exchange(ref _state, null);
                RotationEngine.Reset();
                FrequencyCapManager.Reset();
                SessionRegistry.ClearAll();
                OpenGraphMetadataFetcher.ClearCache();
                PreflightProber = new HttpPreflightProber(SystemElapsedClock.Instance);
                HostResolver = DnsHostResolver.Instance;
                PlatformBridge = null;
                UrlAdsLogger.Enabled = false;
                MainThreadDispatcher.CustomDispatcher = null;
            }
        }
    }
}
