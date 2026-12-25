using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// Callback interface for interstitial presentation, click, dismissal, and runtime errors.
    /// All methods are guaranteed to be invoked on the Unity Main Thread.
    /// </summary>
    public interface IUrlInterstitialShowCallback
    {
        void OnAdShowed(UrlAdItem adItem);
        void OnAdClicked(UrlAdItem adItem, string targetUrl);
        void OnAdDismissed(UrlAdItem adItem);
        void OnAdError(UrlAdItem adItem, UrlAdError error);
    }
}
