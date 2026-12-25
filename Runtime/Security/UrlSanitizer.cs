using System;
using System.Collections.Generic;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Security
{
    /// <summary>
    /// Strict URL validator and domain policy enforcer applied at source ingestion,
    /// every HTTP redirect hop, OpenGraph fetches, and every external browser launch.
    /// </summary>
    public static class UrlSanitizer
    {
        public const int MaxUrlLength = 2048;
        public const int MaxRedirectHops = 5;

        private const string ApkMimeType = "application/vnd.android.package-archive";

        private static readonly string[] ImageExtensions =
        {
            ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".avif"
        };

        private static readonly string[] DirectVideoExtensions =
        {
            ".mp4", ".webm", ".m3u8"
        };

        private static readonly string[] BlockedDownloadExtensions =
        {
            ".apk", ".xapk", ".apks", ".aab", ".dex", ".jar", ".zip", ".exe", ".msi", ".dmg", ".sh", ".bat"
        };

        public static UrlValidationResult Validate(string rawUrl, UrlAdsConfig config)
        {
            if (config == null)
            {
                return ValidateInternal(rawUrl, false, null, null, true);
            }
            return ValidateInternal(rawUrl, config.AllowHttp, config.AllowedDomains, config.BlockedDomains, true);
        }

        public static UrlValidationResult Validate(
            string rawUrl,
            bool allowHttp = false,
            IEnumerable<string> allowedDomains = null,
            IEnumerable<string> blockedDomains = null)
        {
            return ValidateInternal(rawUrl, allowHttp, allowedDomains, blockedDomains, false);
        }

        private static UrlValidationResult ValidateInternal(
            string rawUrl,
            bool allowHttp,
            IEnumerable<string> allowedDomains,
            IEnumerable<string> blockedDomains,
            bool alreadyNormalized)
        {
            if (rawUrl == null)
            {
                return UrlValidationResult.Invalid("URL is null");
            }

            // Reject ASCII control characters anywhere in the raw input (including \0, \r, \n, \t)
            for (int i = 0; i < rawUrl.Length; i++)
            {
                int code = rawUrl[i];
                if (code <= 0x1F || code == 0x7F)
                {
                    return UrlValidationResult.Invalid("URL contains prohibited control characters");
                }
            }

            string trimmed = rawUrl.Trim();
            if (trimmed.Length == 0)
            {
                return UrlValidationResult.Invalid("URL is blank");
            }

            if (trimmed.Length > MaxUrlLength)
            {
                return UrlValidationResult.Invalid("URL exceeds maximum length of " + MaxUrlLength + " characters");
            }

            if (trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                return UrlValidationResult.Invalid("Protocol-relative URLs are not allowed");
            }

            for (int i = 0; i < trimmed.Length; i++)
            {
                if (char.IsWhiteSpace(trimmed[i]))
                {
                    return UrlValidationResult.Invalid("URL contains unencoded whitespace");
                }
            }

            int schemeEnd = trimmed.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd <= 0)
            {
                // Detect non-authority schemes like javascript:, data:, file:, intent:
                int colonIndex = trimmed.IndexOf(':');
                if (colonIndex > 0)
                {
                    string nonAuthorityScheme = trimmed.Substring(0, colonIndex).ToLowerInvariant();
                    return UrlValidationResult.Invalid("Disallowed URL scheme: " + nonAuthorityScheme);
                }
                return UrlValidationResult.Invalid("Missing URL scheme");
            }

            string rawScheme = trimmed.Substring(0, schemeEnd);
            string scheme = rawScheme.ToLowerInvariant();
            bool isAllowedScheme = scheme == "https" || (allowHttp && scheme == "http");
            if (!isAllowedScheme)
            {
                return UrlValidationResult.Invalid("Disallowed URL scheme: " + scheme);
            }

            // Inspect raw authority before Uri parsing to catch embedded userinfo/credentials reliably
            int authorityStart = schemeEnd + 3;
            int authorityEnd = trimmed.Length;
            for (int i = authorityStart; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                if (ch == '/' || ch == '?' || ch == '#')
                {
                    authorityEnd = i;
                    break;
                }
            }
            string rawAuthority = trimmed.Substring(authorityStart, authorityEnd - authorityStart);
            if (rawAuthority.IndexOf('@') >= 0)
            {
                return UrlValidationResult.Invalid("URL userinfo credentials are not allowed");
            }

            Uri uri;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out uri))
            {
                return UrlValidationResult.Invalid("Malformed URI");
            }

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return UrlValidationResult.Invalid("URL userinfo credentials are not allowed");
            }

            string rawHost = uri.Host;
            if (string.IsNullOrWhiteSpace(rawHost))
            {
                return UrlValidationResult.Invalid("URL host is missing");
            }

            string host = rawHost.ToLowerInvariant().TrimEnd('.');
            if (host.Length == 0)
            {
                return UrlValidationResult.Invalid("URL host is empty after normalization");
            }

            if (uri.Port < -1 || uri.Port == 0 || uri.Port > 65535)
            {
                return UrlValidationResult.Invalid("URL port is out of range");
            }

            ICollection<string> normalizedBlocked = alreadyNormalized
                ? (blockedDomains as HashSet<string> ?? UrlAdsConfig.NormalizeDomains(blockedDomains))
                : UrlAdsConfig.NormalizeDomains(blockedDomains);

            foreach (string domain in normalizedBlocked)
            {
                if (MatchesDomain(host, domain))
                {
                    return UrlValidationResult.Invalid("Host '" + host + "' is blocked by blockedDomains policy");
                }
            }

            ICollection<string> normalizedAllowed = alreadyNormalized
                ? (allowedDomains as HashSet<string> ?? UrlAdsConfig.NormalizeDomains(allowedDomains))
                : UrlAdsConfig.NormalizeDomains(allowedDomains);

            if (normalizedAllowed.Count > 0)
            {
                bool matched = false;
                foreach (string domain in normalizedAllowed)
                {
                    if (MatchesDomain(host, domain))
                    {
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                {
                    return UrlValidationResult.Invalid("Host '" + host + "' is not permitted by allowedDomains policy");
                }
            }

            string normalizedUrl = scheme + trimmed.Substring(rawScheme.Length);
            return UrlValidationResult.Valid(normalizedUrl, scheme, host);
        }

        /// <summary>
        /// Exact host or strict dot-boundary subdomain match.
        /// Example: <c>example.com</c> matches <c>example.com</c> and <c>ads.example.com</c>,
        /// but does NOT match <c>evil-example.com</c> or <c>notexample.com</c>.
        /// </summary>
        public static bool MatchesDomain(string host, string domain)
        {
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(domain)) return false;

            string normalizedHost = host.Trim().ToLowerInvariant().TrimEnd('.');
            string normalizedDomain = domain.Trim().ToLowerInvariant();
            if (normalizedDomain.StartsWith("*.", StringComparison.Ordinal))
            {
                normalizedDomain = normalizedDomain.Substring(2);
            }
            normalizedDomain = normalizedDomain.Trim('.');

            if (normalizedHost.Length == 0 || normalizedDomain.Length == 0) return false;
            return string.Equals(normalizedHost, normalizedDomain, StringComparison.Ordinal)
                || normalizedHost.EndsWith("." + normalizedDomain, StringComparison.Ordinal);
        }

        /// <summary>
        /// Sanitizes a <see cref="UrlAdItem"/> against <paramref name="config"/>.
        /// Returns null if <see cref="UrlAdItem.Url"/> is invalid.
        /// Invalid click or affiliate media URLs are stripped to null.
        /// </summary>
        public static UrlAdItem SanitizeItem(UrlAdItem item, UrlAdsConfig config)
        {
            if (item == null) return null;

            UrlValidationResult urlCheck = Validate(item.Url, config);
            if (!urlCheck.IsValid) return null;

            string safeClickUrl = null;
            if (item.ClickUrl != null)
            {
                UrlValidationResult clickCheck = Validate(item.ClickUrl, config);
                if (clickCheck.IsValid) safeClickUrl = clickCheck.NormalizedUrl;
            }

            AffiliateMetadata safeAffiliate = null;
            if (item.Affiliate != null)
            {
                AffiliateMetadata meta = item.Affiliate;

                string safeImageUrl = null;
                if (meta.ImageUrl != null)
                {
                    UrlValidationResult imgCheck = Validate(meta.ImageUrl, config);
                    if (imgCheck.IsValid) safeImageUrl = imgCheck.NormalizedUrl;
                }

                string safeVideoUrl = null;
                if (meta.VideoUrl != null)
                {
                    UrlValidationResult vidCheck = Validate(meta.VideoUrl, config);
                    if (vidCheck.IsValid) safeVideoUrl = vidCheck.NormalizedUrl;
                }

                string safeProductPageUrl = null;
                if (meta.ProductPageUrl != null)
                {
                    UrlValidationResult pageCheck = Validate(meta.ProductPageUrl, config);
                    if (pageCheck.IsValid) safeProductPageUrl = pageCheck.NormalizedUrl;
                }

                List<string> safeGalleryUrls = new List<string>(meta.GalleryUrls.Count);
                for (int i = 0; i < meta.GalleryUrls.Count; i++)
                {
                    UrlValidationResult mediaCheck = Validate(meta.GalleryUrls[i], config);
                    if (mediaCheck.IsValid) safeGalleryUrls.Add(mediaCheck.NormalizedUrl);
                }

                safeAffiliate = meta.Copy(
                    imageUrl: safeImageUrl,
                    videoUrl: safeVideoUrl,
                    productPageUrl: safeProductPageUrl,
                    galleryUrls: safeGalleryUrls,
                    overrideImageUrl: true,
                    overrideVideoUrl: true,
                    overrideProductPageUrl: true);
            }

            return item.Copy(
                url: urlCheck.NormalizedUrl,
                clickUrl: safeClickUrl,
                affiliate: safeAffiliate,
                overrideClickUrl: true,
                overrideAffiliate: true);
        }

        public static List<UrlAdItem> SanitizeItems(IEnumerable<UrlAdItem> items, UrlAdsConfig config)
        {
            List<UrlAdItem> result = new List<UrlAdItem>();
            if (items == null) return result;
            foreach (UrlAdItem item in items)
            {
                UrlAdItem sanitized = SanitizeItem(item, config);
                if (sanitized != null) result.Add(sanitized);
            }
            return result;
        }

        public static bool IsLikelyImageUrl(string url)
        {
            string path = ExtractLowerPath(url);
            if (path == null) return false;
            return EndsWithAny(path, ImageExtensions);
        }

        public static bool IsLikelyDirectVideoUrl(string url)
        {
            string path = ExtractLowerPath(url);
            if (path == null) return false;
            return EndsWithAny(path, DirectVideoExtensions);
        }

        public static bool IsImageContentType(string contentType)
        {
            if (string.IsNullOrEmpty(contentType)) return false;
            int semi = contentType.IndexOf(';');
            string mediaType = (semi >= 0 ? contentType.Substring(0, semi) : contentType).Trim().ToLowerInvariant();
            return mediaType.StartsWith("image/", StringComparison.Ordinal);
        }

        public static bool IsBlockedDownload(string url, string mimeType)
        {
            if (!string.IsNullOrEmpty(mimeType))
            {
                int semi = mimeType.IndexOf(';');
                string normalizedMime = (semi >= 0 ? mimeType.Substring(0, semi) : mimeType).Trim().ToLowerInvariant();
                if (normalizedMime == ApkMimeType) return true;
            }

            string path = ExtractLowerPath(url);
            if (path == null) return true;
            return EndsWithAny(path, BlockedDownloadExtensions);
        }

        public static string ExtractHost(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return null;
            return string.IsNullOrEmpty(uri.Host) ? null : uri.Host.ToLowerInvariant();
        }

        /// <summary>
        /// Redacts query parameters and fragments before writing any URL to debug logs.
        /// </summary>
        public static string RedactForLogging(string url)
        {
            if (string.IsNullOrEmpty(url)) return "<malformed-url>";
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return "<malformed-url>";

            string scheme = string.IsNullOrEmpty(uri.Scheme) ? "unknown" : uri.Scheme;
            string host = string.IsNullOrEmpty(uri.Host) ? "invalid-host" : uri.Host;
            string path = uri.AbsolutePath ?? string.Empty;
            return scheme + "://" + host + path;
        }

        private static string ExtractLowerPath(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return null;
            return (uri.AbsolutePath ?? string.Empty).ToLowerInvariant();
        }

        private static bool EndsWithAny(string value, string[] extensions)
        {
            for (int i = 0; i < extensions.Length; i++)
            {
                if (value.EndsWith(extensions[i], StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }
}
