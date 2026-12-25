using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using Frogobox.UrlAds.Security;

namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Supported marketplace, app store, and social/creator platforms for native promo card
    /// styling, default CTA labels, and domain allowlist presets.
    /// </summary>
    public enum AffiliatePlatform
    {
        Shopee,
        TikTok,
        PlayStore,
        YouTube,
        TikTokAccount,
        Instagram,
        X,
        LynkId,
        /// <summary>Plain (non-affiliate) Tokopedia product link.</summary>
        Tokopedia,
        /// <summary>Tokopedia store page, e.g. <c>https://www.tokopedia.com/{store}</c>.</summary>
        TokopediaStore,
        /// <summary>Plain (non-affiliate) TikTok Shop product link. Use <see cref="TikTok"/> for affiliate links.</summary>
        TikTokProduct,
        Other
    }

    /// <summary>
    /// Display metadata and default domain set for an <see cref="AffiliatePlatform"/>.
    /// </summary>
    public sealed class AffiliatePlatformDescriptor
    {
        public string DisplayName { get; private set; }
        public string BadgeLabel { get; private set; }
        public string DefaultCtaText { get; private set; }
        public ReadOnlyCollection<string> DefaultDomains { get; private set; }

        internal AffiliatePlatformDescriptor(
            string displayName,
            string badgeLabel,
            string defaultCtaText,
            string[] defaultDomains)
        {
            DisplayName = displayName;
            BadgeLabel = badgeLabel;
            DefaultCtaText = defaultCtaText;
            DefaultDomains = new ReadOnlyCollection<string>(defaultDomains ?? new string[0]);
        }
    }

    /// <summary>
    /// Extension methods and platform detection helpers mirroring <c>AffiliatePlatform.kt</c>.
    /// </summary>
    public static class AffiliatePlatformInfo
    {
        private static readonly Dictionary<AffiliatePlatform, AffiliatePlatformDescriptor> Descriptors =
            new Dictionary<AffiliatePlatform, AffiliatePlatformDescriptor>
            {
                {
                    AffiliatePlatform.Shopee,
                    new AffiliatePlatformDescriptor(
                        "Shopee",
                        "SHOPEE AFFILIATE",
                        "Beli di Shopee",
                        new[] { "s.shopee.co.id", "shopee.co.id", "shp.ee", "shopee.com", "img.susercontent.com" })
                },
                {
                    AffiliatePlatform.TikTok,
                    new AffiliatePlatformDescriptor(
                        "TikTok Shop",
                        "TIKTOK AFFILIATE",
                        "Beli di TikTok Shop",
                        new[]
                        {
                            "vt.tiktok.com", "vm.tiktok.com", "tiktok.com", "shop.tiktok.com",
                            "shop-id.tokopedia.com", "vt.tokopedia.com", "tokopedia.com"
                        })
                },
                {
                    AffiliatePlatform.PlayStore,
                    new AffiliatePlatformDescriptor(
                        "Google Play",
                        "GOOGLE PLAY",
                        "Install di Play Store",
                        new[] { "play.google.com", "play-lh.googleusercontent.com" })
                },
                {
                    AffiliatePlatform.YouTube,
                    new AffiliatePlatformDescriptor(
                        "YouTube",
                        "YOUTUBE",
                        "Tonton di YouTube",
                        new[]
                        {
                            "youtube.com", "youtu.be", "m.youtube.com",
                            "i.ytimg.com", "yt3.googleusercontent.com", "yt3.ggpht.com"
                        })
                },
                {
                    AffiliatePlatform.TikTokAccount,
                    new AffiliatePlatformDescriptor(
                        "TikTok",
                        "TIKTOK",
                        "Ikuti di TikTok",
                        new[] { "tiktok.com", "www.tiktok.com", "m.tiktok.com", "tiktokcdn.com" })
                },
                {
                    AffiliatePlatform.Instagram,
                    new AffiliatePlatformDescriptor(
                        "Instagram",
                        "INSTAGRAM",
                        "Ikuti di Instagram",
                        new[] { "instagram.com", "instagr.am", "cdninstagram.com", "fbcdn.net" })
                },
                {
                    AffiliatePlatform.X,
                    new AffiliatePlatformDescriptor(
                        "X",
                        "X",
                        "Ikuti di X",
                        new[] { "x.com", "twitter.com", "t.co", "pbs.twimg.com" })
                },
                {
                    AffiliatePlatform.LynkId,
                    new AffiliatePlatformDescriptor(
                        "Lynk.id",
                        "LYNK.ID",
                        "Buka di Lynk.id",
                        new[] { "lynk.id", "cdn.lynk.id", "assets.lynk.id", "cdn.lynkid.my.id" })
                },
                {
                    AffiliatePlatform.Tokopedia,
                    new AffiliatePlatformDescriptor(
                        "Tokopedia",
                        "TOKOPEDIA",
                        "Beli di Tokopedia",
                        new[] { "tokopedia.com", "tokopedia.link", "images.tokopedia.net" })
                },
                {
                    AffiliatePlatform.TokopediaStore,
                    new AffiliatePlatformDescriptor(
                        "Toko Tokopedia",
                        "TOKO TOKOPEDIA",
                        "Kunjungi Toko",
                        new[] { "tokopedia.com", "tokopedia.link", "images.tokopedia.net" })
                },
                {
                    AffiliatePlatform.TikTokProduct,
                    new AffiliatePlatformDescriptor(
                        "TikTok Shop",
                        "TIKTOK SHOP",
                        "Lihat di TikTok Shop",
                        new[] { "tiktok.com", "shop-id.tokopedia.com", "vt.tokopedia.com", "ibyteimg.com" })
                },
                {
                    AffiliatePlatform.Other,
                    new AffiliatePlatformDescriptor(
                        "Partner",
                        "PRODUK PILIHAN",
                        "Lihat Produk",
                        new string[0])
                }
            };

        private static readonly HashSet<string> ReservedInstagramSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "p", "reel", "reels", "stories", "explore", "tv", "accounts", "direct", "about"
        };

        private static readonly HashSet<string> ReservedXSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "i", "home", "explore", "search", "intent", "hashtag", "share", "settings", "messages", "compose"
        };

        private static readonly HashSet<string> ReservedLynkSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "login", "register", "signup", "pricing", "blog", "about", "privacy", "terms", "help", "faq"
        };

        private static readonly HashSet<string> ReservedTokopediaSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "about", "affiliate", "blog", "cart", "careers", "categories", "deals", "discovery", "feed",
            "find", "help", "login", "now", "official-store", "order-list", "p", "play", "privacy", "promo",
            "register", "rekomendasi", "s", "search", "terms", "top-up", "wishlist"
        };

        private static readonly HashSet<string> TokopediaStoreTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "product", "review", "etalase", "info", "feed"
        };

        private static readonly Regex TikTokVideoIdRegex = new Regex("^[0-9]{8,24}$", RegexOptions.Compiled);
        private static readonly Regex YouTubeVideoIdRegex = new Regex("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

        private static readonly ReadOnlyCollection<string> AllDomainsList = BuildAllDomains();

        /// <summary>Combined allowlist containing all supported marketplace, Play Store, and social/creator domains.</summary>
        public static ReadOnlyCollection<string> AllDomains
        {
            get { return AllDomainsList; }
        }

        public static AffiliatePlatformDescriptor GetDescriptor(this AffiliatePlatform platform)
        {
            AffiliatePlatformDescriptor desc;
            if (Descriptors.TryGetValue(platform, out desc))
            {
                return desc;
            }
            return Descriptors[AffiliatePlatform.Other];
        }

        public static string GetDisplayName(this AffiliatePlatform platform)
        {
            return GetDescriptor(platform).DisplayName;
        }

        public static string GetBadgeLabel(this AffiliatePlatform platform)
        {
            return GetDescriptor(platform).BadgeLabel;
        }

        public static string GetDefaultCtaText(this AffiliatePlatform platform)
        {
            return GetDescriptor(platform).DefaultCtaText;
        }

        public static ReadOnlyCollection<string> GetDefaultDomains(this AffiliatePlatform platform)
        {
            return GetDescriptor(platform).DefaultDomains;
        }

        /// <summary>True for platforms promoting an account, channel, or store profile instead of a single product.</summary>
        public static bool IsSocialOrCreator(this AffiliatePlatform platform)
        {
            return platform == AffiliatePlatform.YouTube
                || platform == AffiliatePlatform.TikTokAccount
                || platform == AffiliatePlatform.Instagram
                || platform == AffiliatePlatform.X
                || platform == AffiliatePlatform.LynkId
                || platform == AffiliatePlatform.TokopediaStore;
        }

        /// <summary>
        /// Returns the Java enum constant name matching <c>com.frogobox.urlads.model.AffiliatePlatform</c>.
        /// </summary>
        public static string ToAndroidEnumName(this AffiliatePlatform platform)
        {
            switch (platform)
            {
                case AffiliatePlatform.Shopee: return "SHOPEE";
                case AffiliatePlatform.TikTok: return "TIKTOK";
                case AffiliatePlatform.PlayStore: return "PLAY_STORE";
                case AffiliatePlatform.YouTube: return "YOUTUBE";
                case AffiliatePlatform.TikTokAccount: return "TIKTOK_ACCOUNT";
                case AffiliatePlatform.Instagram: return "INSTAGRAM";
                case AffiliatePlatform.X: return "X";
                case AffiliatePlatform.LynkId: return "LYNK_ID";
                case AffiliatePlatform.Tokopedia: return "TOKOPEDIA";
                case AffiliatePlatform.TokopediaStore: return "TOKOPEDIA_STORE";
                case AffiliatePlatform.TikTokProduct: return "TIKTOK_PRODUCT";
                default: return "OTHER";
            }
        }

        /// <summary>
        /// Detects the platform from <paramref name="url"/> using strict dot-boundary host matching.
        /// Lookalike domains such as <c>evil-shopee.co.id</c> or <c>not-lynk.id</c> return <see cref="AffiliatePlatform.Other"/>.
        /// </summary>
        public static AffiliatePlatform Detect(string url)
        {
            string host = string.IsNullOrEmpty(url) ? null : UrlSanitizer.ExtractHost(url);
            if (host == null) return AffiliatePlatform.Other;

            if (MatchesAnyDomain(host, AffiliatePlatform.Shopee)) return AffiliatePlatform.Shopee;
            if (MatchesAnyDomain(host, AffiliatePlatform.PlayStore)) return AffiliatePlatform.PlayStore;
            if (MatchesAnyDomain(host, AffiliatePlatform.YouTube)) return AffiliatePlatform.YouTube;
            if (MatchesAnyDomain(host, AffiliatePlatform.Instagram)) return AffiliatePlatform.Instagram;
            if (MatchesAnyDomain(host, AffiliatePlatform.X)) return AffiliatePlatform.X;
            if (MatchesAnyDomain(host, AffiliatePlatform.LynkId)) return AffiliatePlatform.LynkId;
            if (IsTikTokProfileUrl(url, host)) return AffiliatePlatform.TikTokAccount;
            if (IsTikTokProductUrl(url, host)) return AffiliatePlatform.TikTokProduct;
            if (IsTokopediaHost(host))
            {
                return ExtractTokopediaStoreSlug(url) != null
                    ? AffiliatePlatform.TokopediaStore
                    : AffiliatePlatform.Tokopedia;
            }
            if (MatchesAnyDomain(host, AffiliatePlatform.TikTok)) return AffiliatePlatform.TikTok;

            return AffiliatePlatform.Other;
        }

        /// <summary>
        /// Extracts a displayable <c>@handle</c> from social/creator URLs when present.
        /// Tokopedia store URLs return the store slug without an <c>@</c> prefix.
        /// </summary>
        public static string ExtractHandle(string url)
        {
            return ExtractHandle(url, Detect(url));
        }

        public static string ExtractHandle(string url, AffiliatePlatform platform)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            List<string> segments = ExtractPathSegments(url);
            if (segments.Count == 0) return null;

            string first = segments[0];
            switch (platform)
            {
                case AffiliatePlatform.YouTube:
                case AffiliatePlatform.TikTokAccount:
                case AffiliatePlatform.TikTok:
                    return first.StartsWith("@", StringComparison.Ordinal) && first.Length > 1 ? first : null;

                case AffiliatePlatform.Instagram:
                    {
                        string clean = first.TrimStart('@');
                        if (clean.Length > 0 && !ReservedInstagramSegments.Contains(clean))
                        {
                            return "@" + clean;
                        }
                        return null;
                    }

                case AffiliatePlatform.X:
                    {
                        string clean = first.TrimStart('@');
                        if (clean.Length > 0 && !ReservedXSegments.Contains(clean))
                        {
                            return "@" + clean;
                        }
                        return null;
                    }

                case AffiliatePlatform.LynkId:
                    {
                        string clean = first.TrimStart('@');
                        if (clean.Length > 0 && !ReservedLynkSegments.Contains(clean))
                        {
                            return "@" + clean;
                        }
                        return null;
                    }

                case AffiliatePlatform.TokopediaStore:
                    return ExtractTokopediaStoreSlug(url);

                default:
                    return null;
            }
        }

        /// <summary>
        /// Extracts an 11-character YouTube video ID from watch, shorts, embed, live, or youtu.be URLs.
        /// </summary>
        public static string ExtractYouTubeVideoId(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return null;

            string host = uri.Host != null ? uri.Host.ToLowerInvariant() : null;
            if (string.IsNullOrEmpty(host)) return null;

            List<string> segments = ExtractPathSegments(url);
            string candidate = null;

            if (UrlSanitizer.MatchesDomain(host, "youtu.be"))
            {
                candidate = segments.Count > 0 ? segments[0] : null;
            }
            else if (UrlSanitizer.MatchesDomain(host, "youtube.com"))
            {
                string first = segments.Count > 0 ? segments[0].ToLowerInvariant() : null;
                if (first == "watch")
                {
                    candidate = ParseQueryParam(uri.Query, "v");
                }
                else if (first == "shorts" || first == "embed" || first == "live")
                {
                    candidate = segments.Count > 1 ? segments[1] : null;
                }
                else
                {
                    candidate = ParseQueryParam(uri.Query, "v");
                }
            }

            if (candidate != null && YouTubeVideoIdRegex.IsMatch(candidate))
            {
                return candidate;
            }
            return null;
        }

        /// <summary>
        /// Extracts the video ID from full <c>tiktok.com/@user/video/{id}</c> URLs.
        /// Short links such as <c>vt.tiktok.com</c> do not contain the ID and return null.
        /// </summary>
        public static string ExtractTikTokVideoId(string url)
        {
            string host = string.IsNullOrEmpty(url) ? null : UrlSanitizer.ExtractHost(url);
            if (host == null || !UrlSanitizer.MatchesDomain(host, "tiktok.com")) return null;

            List<string> segments = ExtractPathSegments(url);
            if (segments.Count < 3 || !segments[0].StartsWith("@", StringComparison.Ordinal) || segments[1] != "video")
            {
                return null;
            }

            string videoId = segments[2];
            return TikTokVideoIdRegex.IsMatch(videoId) ? videoId : null;
        }

        /// <summary>
        /// Returns true when <paramref name="url"/> points to a YouTube channel/profile rather than a single video.
        /// </summary>
        public static bool IsYouTubeChannelUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (ExtractYouTubeVideoId(url) != null) return false;

            string host = UrlSanitizer.ExtractHost(url);
            if (host == null || !UrlSanitizer.MatchesDomain(host, "youtube.com")) return false;

            List<string> segments = ExtractPathSegments(url);
            if (segments.Count == 0) return false;

            string first = segments[0];
            string lower = first.ToLowerInvariant();
            return first.StartsWith("@", StringComparison.Ordinal)
                || lower == "channel"
                || lower == "c"
                || lower == "user";
        }

        private static bool MatchesAnyDomain(string host, AffiliatePlatform platform)
        {
            ReadOnlyCollection<string> domains = platform.GetDefaultDomains();
            for (int i = 0; i < domains.Count; i++)
            {
                if (UrlSanitizer.MatchesDomain(host, domains[i])) return true;
            }
            return false;
        }

        private static bool IsTikTokProfileUrl(string url, string host)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!UrlSanitizer.MatchesDomain(host, "tiktok.com")) return false;
            if (host.StartsWith("vt.", StringComparison.Ordinal)
                || host.StartsWith("vm.", StringComparison.Ordinal)
                || host.StartsWith("shop.", StringComparison.Ordinal))
            {
                return false;
            }

            List<string> segments = ExtractPathSegments(url);
            return segments.Count == 1 && segments[0].StartsWith("@", StringComparison.Ordinal) && segments[0].Length > 1;
        }

        private static bool IsTikTokProductUrl(string url, string host)
        {
            if (UrlSanitizer.MatchesDomain(host, "vt.tokopedia.com")) return true;
            if (!UrlSanitizer.MatchesDomain(host, "tiktok.com")
                && !UrlSanitizer.MatchesDomain(host, "shop-id.tokopedia.com"))
            {
                return false;
            }

            List<string> rawSegments = ExtractPathSegments(url);
            if (rawSegments.Count > 0 && rawSegments[0].StartsWith("@", StringComparison.Ordinal)) return false;

            List<string> segments = new List<string>(rawSegments.Count);
            for (int i = 0; i < rawSegments.Count; i++)
            {
                segments.Add(rawSegments[i].ToLowerInvariant());
            }

            int pdpIndex = segments.IndexOf("pdp");
            int viewIndex = segments.IndexOf("view");

            bool hasPdp = pdpIndex >= 0 && pdpIndex <= 1 && segments.Count > pdpIndex + 1;
            bool hasViewProduct = viewIndex >= 0 && viewIndex <= 1
                && viewIndex + 1 < segments.Count
                && segments[viewIndex + 1] == "product"
                && segments.Count > viewIndex + 2;

            return hasPdp || hasViewProduct;
        }

        private static bool IsTokopediaHost(string host)
        {
            if (UrlSanitizer.MatchesDomain(host, "shop-id.tokopedia.com")
                || UrlSanitizer.MatchesDomain(host, "vt.tokopedia.com"))
            {
                return false;
            }
            return UrlSanitizer.MatchesDomain(host, "tokopedia.com")
                || UrlSanitizer.MatchesDomain(host, "tokopedia.link");
        }

        private static string ExtractTokopediaStoreSlug(string url)
        {
            string host = UrlSanitizer.ExtractHost(url);
            if (host != "tokopedia.com" && host != "www.tokopedia.com" && host != "m.tokopedia.com")
            {
                return null;
            }

            List<string> segments = ExtractPathSegments(url);
            if (segments.Count == 0) return null;

            string slug = segments[0];
            if (ReservedTokopediaSegments.Contains(slug)) return null;

            bool isStorePage = segments.Count == 1 || TokopediaStoreTabs.Contains(segments[1]);
            return isStorePage ? slug : null;
        }

        private static List<string> ExtractPathSegments(string url)
        {
            List<string> result = new List<string>();
            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return result;

            string path = uri.AbsolutePath;
            if (string.IsNullOrEmpty(path)) return result;

            string[] parts = path.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (trimmed.Length > 0) result.Add(trimmed);
            }
            return result;
        }

        private static string ParseQueryParam(string rawQuery, string key)
        {
            if (string.IsNullOrWhiteSpace(rawQuery)) return null;
            string query = rawQuery.StartsWith("?", StringComparison.Ordinal) ? rawQuery.Substring(1) : rawQuery;
            string[] parts = query.Split('&');
            for (int i = 0; i < parts.Length; i++)
            {
                int eq = parts[i].IndexOf('=');
                if (eq <= 0) continue;
                string k = parts[i].Substring(0, eq);
                if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
                {
                    string v = parts[i].Substring(eq + 1);
                    return string.IsNullOrWhiteSpace(v) ? null : v;
                }
            }
            return null;
        }

        private static ReadOnlyCollection<string> BuildAllDomains()
        {
            List<string> list = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AffiliatePlatform[] order =
            {
                AffiliatePlatform.Shopee,
                AffiliatePlatform.TikTok,
                AffiliatePlatform.PlayStore,
                AffiliatePlatform.YouTube,
                AffiliatePlatform.TikTokAccount,
                AffiliatePlatform.Instagram,
                AffiliatePlatform.X,
                AffiliatePlatform.LynkId,
                AffiliatePlatform.Tokopedia,
                AffiliatePlatform.TokopediaStore,
                AffiliatePlatform.TikTokProduct
            };

            for (int i = 0; i < order.Length; i++)
            {
                ReadOnlyCollection<string> domains = order[i].GetDefaultDomains();
                for (int j = 0; j < domains.Count; j++)
                {
                    if (seen.Add(domains[j]))
                    {
                        list.Add(domains[j]);
                    }
                }
            }

            return new ReadOnlyCollection<string>(list);
        }
    }
}
