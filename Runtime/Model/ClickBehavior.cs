namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Controls how user-initiated ad clicks (link tap with gesture or native CTA tap) are handled.
    /// </summary>
    public enum ClickBehavior
    {
        /// <summary>Opens the validated destination URL in an external browser.</summary>
        ExternalBrowser,

        /// <summary>Navigates to the validated destination URL inside the interstitial WebView.</summary>
        InAppWebView,

        /// <summary>Notifies <see cref="Api.IUrlInterstitialShowCallback.OnAdClicked"/> without navigating.</summary>
        CallbackOnly
    }
}
