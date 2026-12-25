using System.Collections.Generic;
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;
#if UNITY_5_3_OR_NEWER
using Frogobox.UrlAds.UI;
#endif

namespace Frogobox.UrlAds.Bridge
{
    /// <summary>
    /// Cross-platform pure-Unity presentation bridge used in the Unity Editor, Standalone,
    /// iOS, WebGL, and Android builds where the native AAR is not bundled.
    /// </summary>
    public sealed class UnityFallbackInterstitialBridge : IPlatformInterstitialBridge
    {
        public bool HandlesInitialization { get { return false; } }
        public bool IsReady { get { return false; } }

        public void Initialize(UrlAdsConfig config) { }
        public void UpdateSources(IEnumerable<UrlAdItem> items) { }
        public void ResetSessionFrequencyCap() { }
        public void Load(IUrlInterstitialLoadCallback callback) { }

        public void Show(InterstitialSession session, IUrlInterstitialShowCallback callback)
        {
            if (session == null) return;
#if UNITY_5_3_OR_NEWER
            UrlInterstitialOverlayView.Present(session);
#else
            if (session.TryMarkImpressionDispatched())
            {
                session.OnShowedInternal();
                if (callback != null) callback.OnAdShowed(session.AdItem);
            }
#endif
        }

        public void Destroy() { }
    }
}
