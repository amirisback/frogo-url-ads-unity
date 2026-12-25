#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;
using UnityEngine;

namespace Frogobox.UrlAds.Bridge
{
    /// <summary>
    /// Native Android bridge invoking <c>com.frogobox.urlads.api.UrlAdsSdk</c> and
    /// <c>com.frogobox.urlads.api.UrlInterstitialAd</c> directly via JNI (<see cref="AndroidJavaClass"/>
    /// / <see cref="AndroidJavaObject"/> / <see cref="AndroidJavaProxy"/>).
    /// Provides full native parity: hardened WebView, Safe Browsing, 15 native &amp; playable
    /// affiliate cards, TikTok official Embed Player, and <c>filterTouchesWhenObscured</c>.
    /// </summary>
    public sealed class AndroidUrlAdsBridge : IPlatformInterstitialBridge
    {
        private const string SdkClassName = "com.frogobox.urlads.api.UrlAdsSdk";
        private const string InterstitialClassName = "com.frogobox.urlads.api.UrlInterstitialAd";
        private const string ConfigBuilderClassName = "com.frogobox.urlads.model.UrlAdsConfig$Builder";
        private const string ItemBuilderClassName = "com.frogobox.urlads.model.UrlAdItem$Builder";
        private const string AffiliateBuilderClassName = "com.frogobox.urlads.model.AffiliateMetadata$Builder";
        private const string RotationEnumName = "com.frogobox.urlads.model.RotationStrategy";
        private const string ClickEnumName = "com.frogobox.urlads.model.ClickBehavior";
        private const string ContentTypeEnumName = "com.frogobox.urlads.model.AdContentType";
        private const string PlatformEnumName = "com.frogobox.urlads.model.AffiliatePlatform";
        private const string LoadCallbackInterfaceName = "com.frogobox.urlads.api.UrlInterstitialLoadCallback";
        private const string ShowCallbackInterfaceName = "com.frogobox.urlads.api.UrlInterstitialShowCallback";

        private AndroidJavaObject _interstitial;
        private readonly Dictionary<string, UrlAdItem> _itemsById = new Dictionary<string, UrlAdItem>(StringComparer.Ordinal);

        public bool HandlesInitialization { get { return true; } }

        public bool IsReady
        {
            get
            {
                if (_interstitial == null) return false;
                try
                {
                    return _interstitial.Call<bool>("isReady");
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool IsNativeAarAvailable()
        {
            try
            {
                using (AndroidJavaClass cls = new AndroidJavaClass(SdkClassName))
                {
                    return cls.GetRawClass() != IntPtr.Zero;
                }
            }
            catch
            {
                return false;
            }
        }

        public void Initialize(UrlAdsConfig config)
        {
            CacheItems(config.AdSources);
            using (AndroidJavaObject activity = GetCurrentActivity())
            using (AndroidJavaObject appContext = activity.Call<AndroidJavaObject>("getApplicationContext"))
            using (AndroidJavaObject javaConfig = BuildJavaConfig(config))
            using (AndroidJavaClass sdkClass = new AndroidJavaClass(SdkClassName))
            {
                sdkClass.CallStatic("initialize", appContext, javaConfig);
                if (_interstitial != null)
                {
                    _interstitial.Call("destroy");
                    _interstitial.Dispose();
                }
                _interstitial = new AndroidJavaObject(InterstitialClassName, appContext);
            }
        }

        public void UpdateSources(IEnumerable<UrlAdItem> items)
        {
            List<UrlAdItem> list = new List<UrlAdItem>();
            if (items != null)
            {
                foreach (UrlAdItem item in items)
                {
                    if (item != null) list.Add(item);
                }
            }
            CacheItems(list);
            using (AndroidJavaObject javaList = BuildJavaItemList(list))
            using (AndroidJavaClass sdkClass = new AndroidJavaClass(SdkClassName))
            {
                sdkClass.CallStatic("updateSources", javaList);
            }
        }

        public void ResetSessionFrequencyCap()
        {
            using (AndroidJavaClass sdkClass = new AndroidJavaClass(SdkClassName))
            {
                sdkClass.CallStatic("resetSessionFrequencyCap");
            }
        }

        public void Load(IUrlInterstitialLoadCallback callback)
        {
            EnsureInterstitial();
            AndroidJavaProxy proxy = callback != null ? new LoadCallbackProxy(callback, _itemsById) : null;
            _interstitial.Call("load", proxy);
        }

        public void Show(InterstitialSession session, IUrlInterstitialShowCallback callback)
        {
            EnsureInterstitial();
            using (AndroidJavaObject activity = GetCurrentActivity())
            {
                AndroidJavaProxy proxy = callback != null ? new ShowCallbackProxy(callback, _itemsById) : null;
                _interstitial.Call("show", activity, proxy);
            }
        }

        public void Destroy()
        {
            if (_interstitial != null)
            {
                _interstitial.Call("destroy");
                _interstitial.Dispose();
                _interstitial = null;
            }
        }

        private void EnsureInterstitial()
        {
            if (_interstitial != null) return;
            using (AndroidJavaObject activity = GetCurrentActivity())
            using (AndroidJavaObject appContext = activity.Call<AndroidJavaObject>("getApplicationContext"))
            {
                _interstitial = new AndroidJavaObject(InterstitialClassName, appContext);
            }
        }

        private void CacheItems(IEnumerable<UrlAdItem> items)
        {
            _itemsById.Clear();
            if (items == null) return;
            foreach (UrlAdItem item in items)
            {
                if (item != null) _itemsById[item.Id] = item;
            }
        }

        private static AndroidJavaObject GetCurrentActivity()
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        private static AndroidJavaObject BuildJavaConfig(UrlAdsConfig config)
        {
            AndroidJavaObject builder = new AndroidJavaObject(ConfigBuilderClassName);
            using (AndroidJavaObject javaItems = BuildJavaItemList(config.AdSources))
            using (AndroidJavaObject rotation = GetEnumValue(RotationEnumName, ToRotationEnumName(config.RotationStrategy)))
            using (AndroidJavaObject click = GetEnumValue(ClickEnumName, ToClickEnumName(config.ClickBehavior)))
            using (AndroidJavaObject allowed = BuildJavaSet(config.AllowedDomains))
            using (AndroidJavaObject blocked = BuildJavaSet(config.BlockedDomains))
            {
                builder.Call<AndroidJavaObject>("adSources", javaItems);
                builder.Call<AndroidJavaObject>("rotationStrategy", rotation);
                builder.Call<AndroidJavaObject>("defaultCloseDelaySeconds", config.DefaultCloseDelaySeconds);
                builder.Call<AndroidJavaObject>("loadTimeoutMillis", config.LoadTimeoutMillis);
                builder.Call<AndroidJavaObject>("maxFallbackAttempts", config.MaxFallbackAttempts);
                builder.Call<AndroidJavaObject>("cooldownSeconds", config.CooldownSeconds);
                if (config.MaxImpressionsPerSession.HasValue)
                {
                    using (AndroidJavaObject boxed = new AndroidJavaObject("java.lang.Integer", config.MaxImpressionsPerSession.Value))
                    {
                        builder.Call<AndroidJavaObject>("maxImpressionsPerSession", boxed);
                    }
                }
                builder.Call<AndroidJavaObject>("allowHttp", config.AllowHttp);
                builder.Call<AndroidJavaObject>("clickBehavior", click);
                builder.Call<AndroidJavaObject>("allowedDomains", allowed);
                builder.Call<AndroidJavaObject>("blockedDomains", blocked);
                builder.Call<AndroidJavaObject>("enableDebugLogging", config.EnableDebugLogging);
                return builder.Call<AndroidJavaObject>("build");
            }
        }

        private static AndroidJavaObject BuildJavaItemList(IList<UrlAdItem> items)
        {
            AndroidJavaObject list = new AndroidJavaObject("java.util.ArrayList");
            if (items == null) return list;
            for (int i = 0; i < items.Count; i++)
            {
                using (AndroidJavaObject javaItem = BuildJavaItem(items[i]))
                {
                    list.Call<bool>("add", javaItem);
                }
            }
            return list;
        }

        private static AndroidJavaObject BuildJavaItem(UrlAdItem item)
        {
            AndroidJavaObject builder = new AndroidJavaObject(ItemBuilderClassName, item.Url);
            builder.Call<AndroidJavaObject>("id", item.Id);
            if (item.Title != null) builder.Call<AndroidJavaObject>("title", item.Title);
            if (item.CtaText != null) builder.Call<AndroidJavaObject>("ctaText", item.CtaText);
            if (item.ClickUrl != null) builder.Call<AndroidJavaObject>("clickUrl", item.ClickUrl);
            if (item.DurationSeconds.HasValue)
            {
                using (AndroidJavaObject boxed = new AndroidJavaObject("java.lang.Integer", item.DurationSeconds.Value))
                {
                    builder.Call<AndroidJavaObject>("durationSeconds", boxed);
                }
            }
            builder.Call<AndroidJavaObject>("weight", item.Weight);
            using (AndroidJavaObject contentType = GetEnumValue(ContentTypeEnumName, ToContentTypeEnumName(item.ContentType)))
            {
                builder.Call<AndroidJavaObject>("contentType", contentType);
            }
            if (item.ClickBehavior.HasValue)
            {
                using (AndroidJavaObject cb = GetEnumValue(ClickEnumName, ToClickEnumName(item.ClickBehavior.Value)))
                {
                    builder.Call<AndroidJavaObject>("clickBehavior", cb);
                }
            }
            if (item.Affiliate != null)
            {
                using (AndroidJavaObject aff = BuildJavaAffiliate(item.Affiliate))
                {
                    builder.Call<AndroidJavaObject>("affiliate", aff);
                }
            }
            return builder.Call<AndroidJavaObject>("build");
        }

        private static AndroidJavaObject BuildJavaAffiliate(AffiliateMetadata meta)
        {
            using (AndroidJavaObject platform = GetEnumValue(PlatformEnumName, meta.Platform.ToAndroidEnumName()))
            using (AndroidJavaObject gallery = BuildJavaStringList(meta.GalleryUrls))
            {
                AndroidJavaObject builder = new AndroidJavaObject(AffiliateBuilderClassName, platform);
                if (meta.ProductId != null) builder.Call<AndroidJavaObject>("productId", meta.ProductId);
                if (meta.Price != null) builder.Call<AndroidJavaObject>("price", meta.Price);
                if (meta.SoldCount != null) builder.Call<AndroidJavaObject>("soldCount", meta.SoldCount);
                if (meta.ShopName != null) builder.Call<AndroidJavaObject>("shopName", meta.ShopName);
                if (meta.ImageUrl != null) builder.Call<AndroidJavaObject>("imageUrl", meta.ImageUrl);
                if (meta.VideoUrl != null) builder.Call<AndroidJavaObject>("videoUrl", meta.VideoUrl);
                if (meta.ProductPageUrl != null) builder.Call<AndroidJavaObject>("productPageUrl", meta.ProductPageUrl);
                builder.Call<AndroidJavaObject>("galleryUrls", gallery);
                return builder.Call<AndroidJavaObject>("build");
            }
        }

        private static AndroidJavaObject BuildJavaStringList(IEnumerable<string> values)
        {
            AndroidJavaObject list = new AndroidJavaObject("java.util.ArrayList");
            if (values != null)
            {
                foreach (string v in values)
                {
                    if (v != null) list.Call<bool>("add", v);
                }
            }
            return list;
        }

        private static AndroidJavaObject BuildJavaSet(IEnumerable<string> values)
        {
            AndroidJavaObject set = new AndroidJavaObject("java.util.LinkedHashSet");
            if (values != null)
            {
                foreach (string v in values)
                {
                    if (v != null) set.Call<bool>("add", v);
                }
            }
            return set;
        }

        private static AndroidJavaObject GetEnumValue(string enumClassName, string constantName)
        {
            using (AndroidJavaClass enumClass = new AndroidJavaClass(enumClassName))
            {
                return enumClass.GetStatic<AndroidJavaObject>(constantName);
            }
        }

        private static string ToRotationEnumName(RotationStrategy strategy)
        {
            switch (strategy)
            {
                case RotationStrategy.Random: return "RANDOM";
                case RotationStrategy.Weighted: return "WEIGHTED";
                default: return "SEQUENTIAL";
            }
        }

        private static string ToClickEnumName(ClickBehavior behavior)
        {
            switch (behavior)
            {
                case ClickBehavior.InAppWebView: return "IN_APP_WEBVIEW";
                case ClickBehavior.CallbackOnly: return "CALLBACK_ONLY";
                default: return "EXTERNAL_BROWSER";
            }
        }

        private static string ToContentTypeEnumName(AdContentType type)
        {
            switch (type)
            {
                case AdContentType.WebPage: return "WEB_PAGE";
                case AdContentType.Image: return "IMAGE";
                case AdContentType.AffiliateCard: return "AFFILIATE_CARD";
                case AdContentType.Video: return "VIDEO";
                default: return "AUTO";
            }
        }

        private static UrlAdItem ResolveManagedItem(AndroidJavaObject javaItem, Dictionary<string, UrlAdItem> cache)
        {
            if (javaItem == null) return null;
            string id = javaItem.Call<string>("getId");
            UrlAdItem cached;
            if (id != null && cache.TryGetValue(id, out cached))
            {
                return cached;
            }
            string url = javaItem.Call<string>("getUrl");
            string title = javaItem.Call<string>("getTitle");
            string cta = javaItem.Call<string>("getCtaText");
            string clickUrl = javaItem.Call<string>("getClickUrl");
            return new UrlAdItem(url: url, id: id, title: title, ctaText: cta, clickUrl: clickUrl);
        }

        private static UrlAdError ConvertJavaError(AndroidJavaObject javaError)
        {
            if (javaError == null)
            {
                return new UrlAdError(UrlAdErrorCode.WebRenderError, "Unknown native error");
            }
            string msg = javaError.Call<string>("getMessage");
            string codeName = "WEB_RENDER_ERROR";
            using (AndroidJavaObject codeObj = javaError.Call<AndroidJavaObject>("getCode"))
            {
                if (codeObj != null) codeName = codeObj.Call<string>("name");
            }
            return new UrlAdError(ParseErrorCode(codeName), msg);
        }

        private static UrlAdErrorCode ParseErrorCode(string name)
        {
            switch (name)
            {
                case "NOT_INITIALIZED": return UrlAdErrorCode.NotInitialized;
                case "EMPTY_OR_INVALID_SOURCES": return UrlAdErrorCode.EmptyOrInvalidSources;
                case "NETWORK_UNAVAILABLE": return UrlAdErrorCode.NetworkUnavailable;
                case "LOAD_TIMEOUT": return UrlAdErrorCode.LoadTimeout;
                case "ALL_FALLBACKS_FAILED": return UrlAdErrorCode.AllFallbacksFailed;
                case "FREQUENCY_CAPPED": return UrlAdErrorCode.FrequencyCapped;
                case "AD_NOT_READY": return UrlAdErrorCode.AdNotReady;
                case "INVALID_ACTIVITY_STATE": return UrlAdErrorCode.InvalidActivityState;
                case "ALREADY_SHOWING": return UrlAdErrorCode.AlreadyShowing;
                default: return UrlAdErrorCode.WebRenderError;
            }
        }

        private sealed class LoadCallbackProxy : AndroidJavaProxy
        {
            private readonly IUrlInterstitialLoadCallback _callback;
            private readonly Dictionary<string, UrlAdItem> _cache;

            public LoadCallbackProxy(IUrlInterstitialLoadCallback callback, Dictionary<string, UrlAdItem> cache)
                : base(LoadCallbackInterfaceName)
            {
                _callback = callback;
                _cache = cache;
            }

            public void onAdLoaded(AndroidJavaObject adItem)
            {
                UrlAdItem item = ResolveManagedItem(adItem, _cache);
                MainThreadDispatcher.Post(delegate { _callback.OnAdLoaded(item); });
            }

            public void onAdFailedToLoad(AndroidJavaObject error)
            {
                UrlAdError err = ConvertJavaError(error);
                MainThreadDispatcher.Post(delegate { _callback.OnAdFailedToLoad(err); });
            }
        }

        private sealed class ShowCallbackProxy : AndroidJavaProxy
        {
            private readonly IUrlInterstitialShowCallback _callback;
            private readonly Dictionary<string, UrlAdItem> _cache;

            public ShowCallbackProxy(IUrlInterstitialShowCallback callback, Dictionary<string, UrlAdItem> cache)
                : base(ShowCallbackInterfaceName)
            {
                _callback = callback;
                _cache = cache;
            }

            public void onAdShowed(AndroidJavaObject adItem)
            {
                UrlAdItem item = ResolveManagedItem(adItem, _cache);
                MainThreadDispatcher.Post(delegate { _callback.OnAdShowed(item); });
            }

            public void onAdClicked(AndroidJavaObject adItem, string targetUrl)
            {
                UrlAdItem item = ResolveManagedItem(adItem, _cache);
                MainThreadDispatcher.Post(delegate { _callback.OnAdClicked(item, targetUrl); });
            }

            public void onAdDismissed(AndroidJavaObject adItem)
            {
                UrlAdItem item = ResolveManagedItem(adItem, _cache);
                MainThreadDispatcher.Post(delegate { _callback.OnAdDismissed(item); });
            }

            public void onAdError(AndroidJavaObject adItem, AndroidJavaObject error)
            {
                UrlAdItem item = ResolveManagedItem(adItem, _cache);
                UrlAdError err = ConvertJavaError(error);
                MainThreadDispatcher.Post(delegate { _callback.OnAdError(item, err); });
            }
        }
    }
}
#endif
