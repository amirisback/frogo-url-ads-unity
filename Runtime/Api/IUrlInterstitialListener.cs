namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// Combined listener interface for callers who prefer a single callback object
    /// for both <see cref="IUrlInterstitialLoadCallback"/> and <see cref="IUrlInterstitialShowCallback"/>.
    /// </summary>
    public interface IUrlInterstitialListener : IUrlInterstitialLoadCallback, IUrlInterstitialShowCallback
    {
    }
}
