using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// Zero-dependency RFC-4180 CSV parser converting Shopee Affiliate and TikTok Shop Affiliate
    /// product exports into <see cref="UrlAdItem"/> entries configured for native
    /// <see cref="AdContentType.AffiliateCard"/> display and external browser launching.
    /// Commission columns (<c>Komisi</c>, <c>Komisi hingga</c>, <c>Commission</c>) are intentionally ignored.
    /// </summary>
    public static class AffiliateCsvParser
    {
        private static readonly HashSet<string> ProductIdHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "id produk", "product id", "item id", "id"
        };

        private static readonly HashSet<string> ProductNameHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "nama produk", "product name", "title", "nama", "name"
        };

        private static readonly HashSet<string> PriceHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "harga", "price"
        };

        private static readonly HashSet<string> SoldHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "penjualan", "sold", "sales", "terjual"
        };

        private static readonly HashSet<string> ShopHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "nama toko", "shop name", "store name", "store", "shop", "toko", "seller"
        };

        private static readonly HashSet<string> AffiliateLinkHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "link komisi ekstra", "extra commission link", "affiliate link",
            "link affiliate", "short link", "shortlink", "tracking link"
        };

        private static readonly HashSet<string> ProductLinkHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "link produk", "product link", "url", "link"
        };

        private static readonly HashSet<string> ImageUrlHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "image url", "gambar", "foto", "thumbnail", "image", "cover", "avatar", "avatar url", "foto profil"
        };

        private static readonly HashSet<string> GalleryUrlHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "gallery urls", "gallery", "post images", "posts", "media urls", "foto post"
        };

        private static readonly HashSet<string> VideoUrlHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "video url", "video", "url video", "link video"
        };

        private static readonly HashSet<string> PlatformHeaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "platform", "marketplace"
        };

        private static readonly Regex WhitespaceRegex = new Regex(@"\s+", RegexOptions.Compiled);
        private static readonly Regex IgTokenRegex = new Regex(@"\big\b", RegexOptions.Compiled);

        public static List<UrlAdItem> Parse(string csv, AffiliatePlatform? defaultPlatform = null)
        {
            if (string.IsNullOrEmpty(csv)) return new List<UrlAdItem>();

            string cleaned = csv.StartsWith("\uFEFF", StringComparison.Ordinal) ? csv.Substring(1) : csv;
            List<List<string>> rows = ParseRfc4180Rows(cleaned);
            if (rows.Count < 2) return new List<UrlAdItem>();

            List<string> headerRow = new List<string>(rows[0].Count);
            for (int i = 0; i < rows[0].Count; i++)
            {
                headerRow.Add(NormalizeHeader(rows[0][i]));
            }

            ColumnMap columns = ColumnMap.FromHeaders(headerRow);
            if (columns.AffiliateLink < 0 && columns.ProductLink < 0) return new List<UrlAdItem>();

            List<UrlAdItem> items = new List<UrlAdItem>(rows.Count - 1);
            for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
            {
                List<string> row = rows[rowIndex];
                if (IsAllBlank(row)) continue;

                string affiliateUrl = GetNormalized(row, columns.AffiliateLink);
                string productUrl = GetNormalized(row, columns.ProductLink);
                string chosenUrl = affiliateUrl ?? productUrl;
                if (chosenUrl == null) continue;

                string rawPlatform = GetNormalized(row, columns.Platform);
                AffiliatePlatform? explicitPlatform = rawPlatform != null ? ParsePlatform(rawPlatform) : null;

                AffiliatePlatform detectedPlatform = AffiliatePlatformInfo.Detect(chosenUrl);
                // A TikTok product URL supplied in an affiliate-link column is an affiliate link
                if (affiliateUrl != null && detectedPlatform == AffiliatePlatform.TikTokProduct)
                {
                    detectedPlatform = AffiliatePlatform.TikTok;
                }

                AffiliatePlatform platform;
                if (explicitPlatform.HasValue)
                {
                    platform = explicitPlatform.Value;
                }
                else if (detectedPlatform != AffiliatePlatform.Other)
                {
                    platform = detectedPlatform;
                }
                else if (defaultPlatform.HasValue)
                {
                    platform = defaultPlatform.Value;
                }
                else
                {
                    platform = AffiliatePlatform.Other;
                }

                string productId = GetNormalized(row, columns.ProductId);
                string title = GetNormalized(row, columns.ProductName);
                string price = GetNormalized(row, columns.Price);
                string soldCount = GetNormalized(row, columns.Sold);
                string shopName = GetNormalized(row, columns.Shop);
                string imageUrl = GetNormalized(row, columns.ImageUrl);
                string videoUrl = GetNormalized(row, columns.VideoUrl);
                string rawGallery = GetNormalized(row, columns.GalleryUrls);

                List<string> galleryUrls = new List<string>();
                if (rawGallery != null)
                {
                    string[] split = rawGallery.Split('|', ';');
                    for (int g = 0; g < split.Length; g++)
                    {
                        string trimmed = split[g].Trim();
                        if (trimmed.Length > 0) galleryUrls.Add(trimmed);
                    }
                }

                string stableId = productId != null
                    ? platform.ToAndroidEnumName().ToLowerInvariant() + "_" + productId
                    : UrlAdItem.GenerateStableId(chosenUrl);

                items.Add(new UrlAdItem(
                    url: chosenUrl,
                    id: stableId,
                    title: title,
                    ctaText: platform.GetDefaultCtaText(),
                    clickUrl: chosenUrl,
                    contentType: AdContentType.AffiliateCard,
                    clickBehavior: ClickBehavior.ExternalBrowser,
                    affiliate: new AffiliateMetadata(
                        platform: platform,
                        productId: productId,
                        price: price,
                        soldCount: soldCount,
                        shopName: shopName,
                        imageUrl: imageUrl,
                        videoUrl: videoUrl,
                        productPageUrl: (productUrl != null && productUrl != chosenUrl) ? productUrl : null,
                        galleryUrls: galleryUrls)));
            }

            return items;
        }

        public static List<UrlAdItem> Parse(Stream inputStream, AffiliatePlatform? defaultPlatform = null)
        {
            if (inputStream == null) return new List<UrlAdItem>();
            using (StreamReader reader = new StreamReader(inputStream, Encoding.UTF8, true, 4096, true))
            {
                return Parse(reader.ReadToEnd(), defaultPlatform);
            }
        }

        private static AffiliatePlatform? ParsePlatform(string raw)
        {
            string value = raw.ToLowerInvariant();
            if (value.IndexOf("shopee", StringComparison.Ordinal) >= 0) return AffiliatePlatform.Shopee;
            if (value.IndexOf("akun tiktok", StringComparison.Ordinal) >= 0
                || value.IndexOf("tiktok account", StringComparison.Ordinal) >= 0
                || value.IndexOf("tiktok profile", StringComparison.Ordinal) >= 0)
            {
                return AffiliatePlatform.TikTokAccount;
            }
            if (value.IndexOf("produk tiktok", StringComparison.Ordinal) >= 0
                || value.IndexOf("tiktok product", StringComparison.Ordinal) >= 0)
            {
                return AffiliatePlatform.TikTokProduct;
            }
            if (value.IndexOf("tiktok", StringComparison.Ordinal) >= 0) return AffiliatePlatform.TikTok;
            if (value.IndexOf("toko tokopedia", StringComparison.Ordinal) >= 0
                || value.IndexOf("tokopedia store", StringComparison.Ordinal) >= 0
                || value.IndexOf("tokopedia shop", StringComparison.Ordinal) >= 0)
            {
                return AffiliatePlatform.TokopediaStore;
            }
            if (value.IndexOf("tokopedia", StringComparison.Ordinal) >= 0) return AffiliatePlatform.Tokopedia;
            if (value.IndexOf("play store", StringComparison.Ordinal) >= 0
                || value.IndexOf("playstore", StringComparison.Ordinal) >= 0
                || value.IndexOf("google play", StringComparison.Ordinal) >= 0)
            {
                return AffiliatePlatform.PlayStore;
            }
            if (value.IndexOf("youtube", StringComparison.Ordinal) >= 0
                || value.IndexOf("youtu.be", StringComparison.Ordinal) >= 0)
            {
                return AffiliatePlatform.YouTube;
            }
            if (value.IndexOf("instagram", StringComparison.Ordinal) >= 0
                || IgTokenRegex.IsMatch(value))
            {
                return AffiliatePlatform.Instagram;
            }
            if (value == "x"
                || value.IndexOf("akun x", StringComparison.Ordinal) >= 0
                || value.IndexOf("twitter", StringComparison.Ordinal) >= 0)
            {
                return AffiliatePlatform.X;
            }
            if (value.IndexOf("lynk", StringComparison.Ordinal) >= 0) return AffiliatePlatform.LynkId;
            return null;
        }

        private static string NormalizeHeader(string raw)
        {
            string replaced = (raw ?? string.Empty).Replace('\u00A0', ' ').Trim();
            return WhitespaceRegex.Replace(replaced, " ").ToLowerInvariant();
        }

        private static string GetNormalized(List<string> row, int index)
        {
            if (index < 0 || index >= row.Count) return null;
            string replaced = (row[index] ?? string.Empty).Replace('\u00A0', ' ').Trim();
            string collapsed = WhitespaceRegex.Replace(replaced, " ");
            return collapsed.Length > 0 ? collapsed : null;
        }

        private static bool IsAllBlank(List<string> row)
        {
            for (int i = 0; i < row.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(row[i])) return false;
            }
            return true;
        }

        public static List<List<string>> ParseRfc4180Rows(string input)
        {
            List<List<string>> rows = new List<List<string>>();
            List<string> currentRow = new List<string>();
            StringBuilder field = new StringBuilder();
            bool inQuotes = false;
            int length = input.Length;

            for (int i = 0; i < length; i++)
            {
                char ch = input[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < length && input[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"')
                    {
                        if (field.Length == 0) inQuotes = true;
                        else field.Append('"');
                    }
                    else if (ch == ',')
                    {
                        currentRow.Add(field.ToString());
                        field.Length = 0;
                    }
                    else if (ch == '\r')
                    {
                        currentRow.Add(field.ToString());
                        field.Length = 0;
                        rows.Add(currentRow);
                        currentRow = new List<string>();
                        if (i + 1 < length && input[i + 1] == '\n') i++;
                    }
                    else if (ch == '\n')
                    {
                        currentRow.Add(field.ToString());
                        field.Length = 0;
                        rows.Add(currentRow);
                        currentRow = new List<string>();
                    }
                    else
                    {
                        field.Append(ch);
                    }
                }
            }

            if (field.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(field.ToString());
                rows.Add(currentRow);
            }

            return rows;
        }

        private sealed class ColumnMap
        {
            public int ProductId;
            public int ProductName;
            public int Price;
            public int Sold;
            public int Shop;
            public int AffiliateLink;
            public int ProductLink;
            public int ImageUrl;
            public int VideoUrl;
            public int GalleryUrls;
            public int Platform;

            public static ColumnMap FromHeaders(List<string> headers)
            {
                return new ColumnMap
                {
                    ProductId = IndexOfAny(headers, ProductIdHeaders),
                    ProductName = IndexOfAny(headers, ProductNameHeaders),
                    Price = IndexOfAny(headers, PriceHeaders),
                    Sold = IndexOfAny(headers, SoldHeaders),
                    Shop = IndexOfAny(headers, ShopHeaders),
                    AffiliateLink = IndexOfAny(headers, AffiliateLinkHeaders),
                    ProductLink = IndexOfAny(headers, ProductLinkHeaders),
                    ImageUrl = IndexOfAny(headers, ImageUrlHeaders),
                    VideoUrl = IndexOfAny(headers, VideoUrlHeaders),
                    GalleryUrls = IndexOfAny(headers, GalleryUrlHeaders),
                    Platform = IndexOfAny(headers, PlatformHeaders)
                };
            }

            private static int IndexOfAny(List<string> headers, HashSet<string> allowed)
            {
                for (int i = 0; i < headers.Count; i++)
                {
                    if (allowed.Contains(headers[i])) return i;
                }
                return -1;
            }
        }
    }
}
