using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// Lightweight zero-dependency Open Graph / Twitter Card metadata fetcher.
    /// <list type="bullet">
    /// <item>Reads bounded <c>&lt;head&gt;</c> slices (up to 2 MB, stopping at <c>&lt;/head&gt;</c>).</item>
    /// <item>On Google Play Store listings, reads 96 KB past <c>&lt;/head&gt;</c> to extract up to 6 HD app screenshots.</item>
    /// <item>Never reads YouTube, Tokopedia, or TikTok pages, because their terms prohibit automated access.</item>
    /// </list>
    /// </summary>
    public static class OpenGraphMetadataFetcher
    {
        private const int MaxHtmlBytes = 2 * 1024 * 1024;
        private const int PostHeadExtraBytes = 96 * 1024;
        private const int MaxScreenshots = 6;
        private const int MaxRedirects = 3;
        private const int ConnectTimeoutMs = 6000;
        private const int MaxCacheEntries = 64;

        private const string UserAgent =
            "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 "
            + "(KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36";

        /// <summary>Sites whose terms prohibit automated access. Their ads use developer-supplied media.</summary>
        private static readonly string[] NoFetchDomains =
        {
            "youtube.com", "youtu.be", "youtube-nocookie.com",
            "tokopedia.com", "tokopedia.link", "tiktok.com"
        };

        private static readonly byte[] HeadCloseLower = Encoding.ASCII.GetBytes("</head>");

        private static readonly Regex MetaTagRegex = new Regex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ImgTagRegex = new Regex(@"<img\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WhitespaceRegex = new Regex(@"\s+", RegexOptions.Compiled);
        private static readonly Regex AttrRegex = new Regex(
            @"([a-zA-Z_:][a-zA-Z0-9_:\-]*)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'>]+))",
            RegexOptions.Compiled);

        private static readonly string[] GenericPlaceholderPatterns =
        {
            "deo.shopeemobile.com/shopee/shopee-mobilemall-live-sg/homepagefe/"
        };

        private static readonly string[] PlayStoreTitleSuffixes =
        {
            " - Apps on Google Play",
            " - Aplikasi di Google Play"
        };

        private static readonly object CacheLock = new object();
        private static readonly LinkedList<string> CacheOrder = new LinkedList<string>();
        private static readonly Dictionary<string, OpenGraphMetadata> Cache = new Dictionary<string, OpenGraphMetadata>(StringComparer.Ordinal);

        public static OpenGraphMetadata FetchBest(IEnumerable<string> candidateUrls, UrlAdsConfig config)
        {
            if (candidateUrls == null) return null;
            OpenGraphMetadata bestFallback = null;
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);

            foreach (string raw in candidateUrls)
            {
                if (raw == null) continue;
                string trimmed = raw.Trim();
                if (trimmed.Length == 0 || !visited.Add(trimmed)) continue;

                OpenGraphMetadata result = Fetch(trimmed, config);
                if (result == null) continue;
                if (result.HasMedia) return result;
                if (bestFallback == null) bestFallback = result;
            }
            return bestFallback;
        }

        public static OpenGraphMetadata Fetch(string rawUrl, UrlAdsConfig config)
        {
            UrlValidationResult initial = UrlSanitizer.Validate(rawUrl, config);
            if (!initial.IsValid) return null;

            string normalizedUrl = initial.NormalizedUrl;
            if (IsFetchProhibited(normalizedUrl)) return null;

            string cacheKey = BuildPolicyCacheKey(normalizedUrl, config);
            lock (CacheLock)
            {
                OpenGraphMetadata cached;
                if (Cache.TryGetValue(cacheKey, out cached))
                {
                    CacheOrder.Remove(cacheKey);
                    CacheOrder.AddLast(cacheKey);
                    return cached;
                }
            }

            string html = FetchHtmlSlice(normalizedUrl, config);
            if (html == null) return null;

            OpenGraphMetadata parsed = ParseHeadHtml(html, normalizedUrl, config);
            lock (CacheLock)
            {
                if (Cache.ContainsKey(cacheKey))
                {
                    CacheOrder.Remove(cacheKey);
                }
                Cache[cacheKey] = parsed;
                CacheOrder.AddLast(cacheKey);
                while (Cache.Count > MaxCacheEntries && CacheOrder.First != null)
                {
                    string oldest = CacheOrder.First.Value;
                    CacheOrder.RemoveFirst();
                    Cache.Remove(oldest);
                }
            }
            return parsed;
        }

        public static string BuildPolicyCacheKey(string normalizedUrl, UrlAdsConfig config)
        {
            List<string> allowed = new List<string>(config.AllowedDomains);
            allowed.Sort(StringComparer.Ordinal);
            List<string> blocked = new List<string>(config.BlockedDomains);
            blocked.Sort(StringComparer.Ordinal);
            return (config.AllowHttp ? "True" : "False")
                + "|" + string.Join(",", allowed.ToArray())
                + "|" + string.Join(",", blocked.ToArray())
                + "|" + normalizedUrl;
        }

        public static void ClearCache()
        {
            lock (CacheLock)
            {
                Cache.Clear();
                CacheOrder.Clear();
            }
        }

        public static bool IsFetchProhibited(string url)
        {
            string host = UrlSanitizer.ExtractHost(url);
            if (host == null) return false;
            for (int i = 0; i < NoFetchDomains.Length; i++)
            {
                if (UrlSanitizer.MatchesDomain(host, NoFetchDomains[i])) return true;
            }
            return false;
        }

        public static string ReadHeadBounded(Stream stream, int maxBytes, int extraBytesAfterHead = 0)
        {
            byte[] buffer = new byte[16 * 1024];
            using (MemoryStream output = new MemoryStream(Math.Min(maxBytes, 64 * 1024)))
            {
                int total = 0;
                int matchIndex = 0;
                bool foundHeadEnd = false;
                int remainingAfterHead = extraBytesAfterHead < 0 ? 0 : extraBytesAfterHead;

                while (total < maxBytes)
                {
                    int allowedToRead = foundHeadEnd
                        ? Math.Min(Math.Min(buffer.Length, maxBytes - total), remainingAfterHead)
                        : Math.Min(buffer.Length, maxBytes - total);

                    if (allowedToRead <= 0) break;
                    int read = stream.Read(buffer, 0, allowedToRead);
                    if (read <= 0) break;

                    if (foundHeadEnd)
                    {
                        output.Write(buffer, 0, read);
                        total += read;
                        remainingAfterHead -= read;
                        if (remainingAfterHead <= 0) break;
                        continue;
                    }

                    int endOffset = read;
                    for (int i = 0; i < read; i++)
                    {
                        byte lowerByte = AsciiToLower(buffer[i]);
                        if (lowerByte == HeadCloseLower[matchIndex])
                        {
                            matchIndex++;
                            if (matchIndex == HeadCloseLower.Length)
                            {
                                foundHeadEnd = true;
                                int bytesAfterHeadInChunk = read - (i + 1);
                                if (extraBytesAfterHead <= 0)
                                {
                                    endOffset = i + 1;
                                }
                                else if (bytesAfterHeadInChunk >= remainingAfterHead)
                                {
                                    endOffset = (i + 1) + remainingAfterHead;
                                    remainingAfterHead = 0;
                                }
                                else
                                {
                                    remainingAfterHead -= bytesAfterHeadInChunk;
                                }
                                break;
                            }
                        }
                        else
                        {
                            matchIndex = (lowerByte == HeadCloseLower[0]) ? 1 : 0;
                        }
                    }

                    output.Write(buffer, 0, endOffset);
                    total += endOffset;
                    if (foundHeadEnd && remainingAfterHead <= 0) break;
                }

                return Encoding.UTF8.GetString(output.ToArray());
            }
        }

        public static OpenGraphMetadata ParseHeadHtml(string html, string baseUrl, UrlAdsConfig config)
        {
            if (html == null) html = string.Empty;

            int headEndIdx = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            string metaSearchSection = headEndIdx < 0 ? html : html.Substring(0, headEndIdx + 7);
            string bodySlice = (headEndIdx >= 0 && headEndIdx + 7 < html.Length)
                ? html.Substring(headEndIdx + 7)
                : string.Empty;

            Dictionary<string, string> tags = new Dictionary<string, string>(StringComparer.Ordinal);
            MatchCollection metaMatches = MetaTagRegex.Matches(metaSearchSection);
            for (int i = 0; i < metaMatches.Count; i++)
            {
                Dictionary<string, string> attrs = ExtractAttributes(metaMatches[i].Value);
                string metaKey = FirstNonEmpty(attrs, "property", "name", "itemprop");
                if (metaKey == null) continue;
                metaKey = metaKey.ToLowerInvariant();

                string content;
                if (!attrs.TryGetValue("content", out content) || string.IsNullOrWhiteSpace(content)) continue;
                if (!tags.ContainsKey(metaKey))
                {
                    tags[metaKey] = content;
                }
            }

            string rawTitle = FirstNonEmpty(tags, "og:title", "twitter:title");
            string cleanTitle = rawTitle != null ? CleanPlatformTitle(rawTitle, baseUrl) : null;

            string rawDesc = FirstNonEmpty(tags, "og:description", "twitter:description", "description");
            string description = !string.IsNullOrWhiteSpace(rawDesc) ? rawDesc.Trim() : null;

            string rawImage = FirstNonEmpty(tags, "og:image:secure_url", "og:image", "twitter:image", "image");
            string rawVideo = FirstNonEmpty(tags, "og:video:secure_url", "og:video:url", "og:video");

            string safeImage = null;
            if (rawImage != null)
            {
                string resolved = ResolveSafeUrl(baseUrl, rawImage, config);
                if (resolved != null && !IsGenericPlaceholderImage(resolved))
                {
                    safeImage = resolved;
                }
            }

            string safeVideo = null;
            if (rawVideo != null)
            {
                string resolved = ResolveSafeUrl(baseUrl, rawVideo, config);
                if (resolved != null && UrlSanitizer.IsLikelyDirectVideoUrl(resolved))
                {
                    safeVideo = resolved;
                }
            }

            List<string> screenshots = (IsPlayStoreUrl(baseUrl) && bodySlice.Length > 0)
                ? ParsePlayStoreScreenshots(bodySlice, baseUrl, safeImage, config)
                : new List<string>();

            return new OpenGraphMetadata(
                title: cleanTitle,
                description: description,
                imageUrl: safeImage,
                videoUrl: safeVideo,
                screenshotUrls: screenshots);
        }

        private static string FetchHtmlSlice(string startUrl, UrlAdsConfig config)
        {
            string currentUrl = startUrl;
            for (int hop = 0; hop <= MaxRedirects; hop++)
            {
                try
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(currentUrl);
                    request.AllowAutoRedirect = false;
                    request.Timeout = ConnectTimeoutMs;
                    request.ReadWriteTimeout = 8000;
                    request.Method = "GET";
                    request.UserAgent = UserAgent;
                    request.Accept = "text/html,application/xhtml+xml;q=0.9";
                    request.Headers["Accept-Language"] = "id-ID,id;q=0.9,en-US;q=0.8,en;q=0.7";

                    HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                    using (response)
                    {
                        int status = (int)response.StatusCode;
                        if (status == 301 || status == 302 || status == 303 || status == 307 || status == 308)
                        {
                            if (hop >= MaxRedirects) return null;
                            string location = response.Headers["Location"];
                            if (string.IsNullOrWhiteSpace(location)) return null;

                            Uri baseUri;
                            Uri nextUri;
                            if (!Uri.TryCreate(currentUrl, UriKind.Absolute, out baseUri)
                                || !Uri.TryCreate(baseUri, location.Trim(), out nextUri))
                            {
                                return null;
                            }

                            UrlValidationResult nextCheck = UrlSanitizer.Validate(nextUri.AbsoluteUri, config);
                            if (!nextCheck.IsValid || IsFetchProhibited(nextCheck.NormalizedUrl)) return null;
                            currentUrl = nextCheck.NormalizedUrl;
                            continue;
                        }

                        if (status < 200 || status > 299) return null;
                        string contentType = (response.ContentType ?? string.Empty).ToLowerInvariant();
                        if (contentType.Length > 0 && contentType.IndexOf("html", StringComparison.Ordinal) < 0) return null;

                        int extraAfterHead = IsPlayStoreUrl(currentUrl) ? PostHeadExtraBytes : 0;
                        using (Stream stream = response.GetResponseStream())
                        {
                            if (stream == null) return null;
                            return ReadHeadBounded(stream, MaxHtmlBytes, extraAfterHead);
                        }
                    }
                }
                catch (Exception ex)
                {
                    UrlAdsLogger.Warn("OpenGraph fetch failed: " + UrlSanitizer.RedactForLogging(currentUrl), ex);
                    return null;
                }
            }
            return null;
        }

        private static List<string> ParsePlayStoreScreenshots(
            string bodyHtml,
            string baseUrl,
            string iconUrl,
            UrlAdsConfig config)
        {
            string iconAssetBase = iconUrl != null ? BeforeEquals(iconUrl) : null;
            HashSet<string> seenAssets = new HashSet<string>(StringComparer.Ordinal);
            List<string> results = new List<string>(MaxScreenshots);

            MatchCollection imgMatches = ImgTagRegex.Matches(bodyHtml);
            for (int i = 0; i < imgMatches.Count; i++)
            {
                Dictionary<string, string> attrs = ExtractAttributes(imgMatches[i].Value);
                string alt;
                attrs.TryGetValue("alt", out alt);
                string itemProp;
                attrs.TryGetValue("itemprop", out itemProp);

                bool isScreenshotTag = (alt != null && alt.ToLowerInvariant().IndexOf("screenshot", StringComparison.Ordinal) >= 0)
                    || string.Equals(itemProp, "image", StringComparison.OrdinalIgnoreCase);

                if (!isScreenshotTag) continue;

                string srcset;
                attrs.TryGetValue("srcset", out srcset);
                string src;
                attrs.TryGetValue("src", out src);
                string candidate = PickBestSrcsetUrl(srcset) ?? src;
                if (candidate == null) continue;

                string safeUrl = ResolveSafeUrl(baseUrl, candidate, config);
                if (safeUrl == null) continue;

                string host = UrlSanitizer.ExtractHost(safeUrl);
                if (host == null || !UrlSanitizer.MatchesDomain(host, "play-lh.googleusercontent.com")) continue;

                string assetBase = BeforeEquals(safeUrl);
                if (iconAssetBase != null && string.Equals(assetBase, iconAssetBase, StringComparison.Ordinal)) continue;

                if (seenAssets.Add(assetBase))
                {
                    results.Add(safeUrl);
                    if (results.Count >= MaxScreenshots) break;
                }
            }
            return results;
        }

        private static string PickBestSrcsetUrl(string srcset)
        {
            if (string.IsNullOrWhiteSpace(srcset)) return null;
            string[] entries = srcset.Split(',');
            string bestUrl = null;
            float bestWeight = float.MinValue;

            for (int i = 0; i < entries.Length; i++)
            {
                string trimmed = entries[i].Trim();
                if (trimmed.Length == 0) continue;
                string[] parts = WhitespaceRegex.Split(trimmed);
                if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0])) continue;

                string url = parts[0];
                string descriptor = parts.Length > 1 ? parts[1].ToLowerInvariant() : string.Empty;
                float weight = 1f;
                float parsed;

                if (descriptor.EndsWith("x", StringComparison.Ordinal))
                {
                    if (float.TryParse(descriptor.Substring(0, descriptor.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                    {
                        weight = parsed;
                    }
                }
                else if (descriptor.EndsWith("w", StringComparison.Ordinal))
                {
                    if (float.TryParse(descriptor.Substring(0, descriptor.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                    {
                        weight = parsed / 500f;
                    }
                }

                if (weight > bestWeight)
                {
                    bestWeight = weight;
                    bestUrl = url;
                }
            }
            return bestUrl;
        }

        private static Dictionary<string, string> ExtractAttributes(string tagHtml)
        {
            Dictionary<string, string> attrs = new Dictionary<string, string>(StringComparer.Ordinal);
            MatchCollection matches = AttrRegex.Matches(tagHtml);
            for (int i = 0; i < matches.Count; i++)
            {
                Match m = matches[i];
                string key = m.Groups[1].Value.ToLowerInvariant();
                string rawVal = m.Groups[2].Value;
                if (rawVal.Length == 0) rawVal = m.Groups[3].Value;
                if (rawVal.Length == 0) rawVal = m.Groups[4].Value;
                attrs[key] = DecodeHtmlEntities(rawVal).Trim();
            }
            return attrs;
        }

        private static bool IsPlayStoreUrl(string url)
        {
            string host = UrlSanitizer.ExtractHost(url);
            return host != null && UrlSanitizer.MatchesDomain(host, "play.google.com");
        }

        private static string CleanPlatformTitle(string title, string baseUrl)
        {
            if (IsPlayStoreUrl(baseUrl))
            {
                for (int i = 0; i < PlayStoreTitleSuffixes.Length; i++)
                {
                    string suffix = PlayStoreTitleSuffixes[i];
                    if (title.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && title.Length > suffix.Length)
                    {
                        return title.Substring(0, title.Length - suffix.Length).Trim();
                    }
                }
            }
            return title.Trim();
        }

        private static bool IsGenericPlaceholderImage(string url)
        {
            string lower = url.ToLowerInvariant();
            for (int i = 0; i < GenericPlaceholderPatterns.Length; i++)
            {
                if (lower.IndexOf(GenericPlaceholderPatterns[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private static string ResolveSafeUrl(string baseUrl, string candidate, UrlAdsConfig config)
        {
            Uri baseUri;
            Uri resolvedUri;
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out baseUri)
                || !Uri.TryCreate(baseUri, candidate.Trim(), out resolvedUri))
            {
                return null;
            }
            UrlValidationResult check = UrlSanitizer.Validate(resolvedUri.AbsoluteUri, config);
            return check.IsValid ? check.NormalizedUrl : null;
        }

        private static string DecodeHtmlEntities(string value)
        {
            return value
                .Replace("&amp;", "&")
                .Replace("&quot;", "\"")
                .Replace("&#39;", "'")
                .Replace("&apos;", "'")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">");
        }

        private static string BeforeEquals(string value)
        {
            int idx = value.IndexOf('=');
            return idx >= 0 ? value.Substring(0, idx) : value;
        }

        private static string FirstNonEmpty(Dictionary<string, string> dict, params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                string val;
                if (dict.TryGetValue(keys[i], out val) && !string.IsNullOrWhiteSpace(val))
                {
                    return val;
                }
            }
            return null;
        }

        private static byte AsciiToLower(byte b)
        {
            return (b >= 65 && b <= 90) ? (byte)(b + 32) : b;
        }
    }
}
