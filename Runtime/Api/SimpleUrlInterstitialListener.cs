using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// Convenience adapter class for callers who only want to override a subset
    /// of <see cref="IUrlInterstitialListener"/> callbacks.
    /// </summary>
    public abstract class SimpleUrlInterstitialListener : IUrlInterstitialListener
    {
        public virtual void OnAdLoaded(UrlAdItem adItem) { }
        public virtual void OnAdFailedToLoad(UrlAdError error) { }
        public virtual void OnAdShowed(UrlAdItem adItem) { }
        public virtual void OnAdClicked(UrlAdItem adItem, string targetUrl) { }
        public virtual void OnAdDismissed(UrlAdItem adItem) { }
        public virtual void OnAdError(UrlAdItem adItem, UrlAdError error) { }
    }
}
