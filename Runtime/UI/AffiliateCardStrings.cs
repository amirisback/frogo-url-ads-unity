using System;

namespace Frogobox.UrlAds.UI
{
    /// <summary>
    /// Shared display strings matching <c>urlads_strings.xml</c> from frogo-url-ads-android.
    /// </summary>
    public static class AffiliateCardStrings
    {
        public const string BadgeLabel = "Ad";
        public const string LoadingMessage = "Loading ad...";
        public const string ErrorTitle = "Ad content unavailable";
        public const string ErrorSubtitle = "This ad could not be displayed right now.";
        public const string ActionClose = "Close";
        public const string DefaultTitle = "Rekomendasi Produk Pilihan";
        public const string TikTokVideoCta = "Tonton di TikTok";
        public const string YouTubeChannelCta = "Subscribe di YouTube";

        public static string FormatCta(string rawCta)
        {
            return rawCta + "  \u2192";
        }

        public static string FormatSold(string soldCount)
        {
            return "Terjual " + soldCount;
        }

        public static string FormatPrice(string rawPrice)
        {
            if (string.IsNullOrWhiteSpace(rawPrice)) return null;
            string trimmed = rawPrice.Trim();
            if (trimmed.StartsWith("rp", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("$", StringComparison.Ordinal)
                || string.Equals(trimmed, "gratis", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "free", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }
            return "Rp" + trimmed;
        }
    }
}
