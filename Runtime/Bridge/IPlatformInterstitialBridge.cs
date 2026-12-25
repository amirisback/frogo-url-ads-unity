using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;
using System.Collections.Generic;

namespace Frogobox.UrlAds.Bridge
{
    /// <summary>
    /// Platform abstraction separating core SDK orchestration from native Android AAR
    /// or pure-Unity uGUI presentation.
    /// </summary>
    public interface IPlatformInterstitialBridge
    {
        bool HandlesInitialization { get; }
        bool IsReady { get; }
        void Initialize(UrlAdsConfig config);
        void UpdateSources(IEnumerable<UrlAdItem> items);
        void ResetSessionFrequencyCap();
        void Load(IUrlInterstitialLoadCallback callback);
        void Show(InterstitialSession session, IUrlInterstitialShowCallback callback);
        void Destroy();
    }
}
