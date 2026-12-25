namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Hints how a <see cref="UrlAdItem.Url"/> should be presented inside the interstitial surface.
    /// </summary>
    public enum AdContentType
    {
        /// <summary>Automatically detects image URLs/Content-Types vs standard web landing pages.</summary>
        Auto,

        /// <summary>Renders the URL directly as an interactive web page in the hardened WebView.</summary>
        WebPage,

        /// <summary>Wraps a direct image URL in a lightweight dark-backdrop aspect-fit HTML stage.</summary>
        Image,

        /// <summary>Renders a lightweight native promo card optimized for marketplace and social affiliate links.</summary>
        AffiliateCard,

        /// <summary>Reserved for future native video support; rendered via WebView fallback in v1.0.0.</summary>
        Video
    }
}
