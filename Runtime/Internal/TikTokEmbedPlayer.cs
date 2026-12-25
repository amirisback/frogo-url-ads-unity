using System.Collections.Generic;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;

namespace Frogobox.UrlAds.Internal
{
    /// <summary>
    /// Helpers for TikTok's official Embed Player URLs and host HTML.
    /// Mirrors <c>TikTokEmbedPlayer.kt</c>. The SDK never reads TikTok pages or raw video files.
    /// </summary>
    public static class TikTokEmbedPlayer
    {
        public const string PlayerBaseUrl = "https://www.tiktok.com/player/v1/";
        public const string PlayerPathPrefix = "/player/";
        private const string PlayerParams =
            "autoplay=1&loop=1&force_muted=1&volume_control=0&fullscreen_button=0&rel=0&native_context_menu=0";

        /// <summary>
        /// Returns the TikTok video ID to play for an ad, or null when regular cards should be used.
        /// An explicit <see cref="AffiliateMetadata.VideoUrl"/> decides on its own so a direct video file is never replaced.
        /// </summary>
        public static string ResolveVideoId(AffiliateMetadata affiliate, string resolvedUrl, UrlAdsConfig config)
        {
            string explicitVideo = (affiliate != null && !string.IsNullOrWhiteSpace(affiliate.VideoUrl))
                ? affiliate.VideoUrl
                : null;

            List<string> candidates = new List<string>(2);
            if (explicitVideo != null)
            {
                candidates.Add(explicitVideo);
            }
            else
            {
                if (resolvedUrl != null) candidates.Add(resolvedUrl);
                if (affiliate != null && affiliate.ProductPageUrl != null) candidates.Add(affiliate.ProductPageUrl);
            }

            string videoId = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                string extracted = AffiliatePlatformInfo.ExtractTikTokVideoId(candidates[i]);
                if (extracted != null)
                {
                    videoId = extracted;
                    break;
                }
            }

            if (videoId == null) return null;
            UrlValidationResult check = UrlSanitizer.Validate(BuildPlayerUrl(videoId), config);
            return check.IsValid ? videoId : null;
        }

        public static string BuildPlayerUrl(string videoId)
        {
            return PlayerBaseUrl + videoId + "?" + PlayerParams;
        }

        public static string BuildHostHtml(string videoId)
        {
            string escapedUrl = BuildPlayerUrl(videoId).Replace("&", "&amp;");
            return "<!DOCTYPE html>\n"
                + "<html><head><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">\n"
                + "<style>html,body{margin:0;height:100%;overflow:hidden;background:transparent}\n"
                + "iframe{display:block;border:0;width:100%;height:100%}</style></head>\n"
                + "<body><iframe id=\"player\" allow=\"autoplay\" src=\"" + escapedUrl + "\"></iframe>\n"
                + "<script>\n"
                + "var player = document.getElementById('player');\n"
                + "window.addEventListener('message', function (event) {\n"
                + "  var data = event.data;\n"
                + "  if (event.source !== player.contentWindow || !data || !data['x-tiktok-player']) return;\n"
                + "  var autoplayBlocked = data.value && data.value.errorCode === 3002;\n"
                + "  if (data.type === 'onPlayerError' && !autoplayBlocked) player.style.display = 'none';\n"
                + "});\n"
                + "</script></body></html>";
        }
    }
}
