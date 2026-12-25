using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// Callback interface for asynchronous interstitial ad preloading.
    /// All methods are guaranteed to be invoked on the Unity Main Thread.
    /// </summary>
    public interface IUrlInterstitialLoadCallback
    {
        void OnAdLoaded(UrlAdItem adItem);
        void OnAdFailedToLoad(UrlAdError error);
    }
}
