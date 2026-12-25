using System;
using System.Text.RegularExpressions;

namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Represents a single URL-backed interstitial ad source.
    /// Enforces Better Ads clamping (<c>0..5</c> seconds) on <see cref="DurationSeconds"/>
    /// and positive weight clamping (<c>&gt;= 1</c>) on <see cref="Weight"/>.
    /// </summary>
    public sealed class UrlAdItem
    {
        private static readonly Regex SharedUrlRegex = new Regex(@"https?://\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WhitespaceRegex = new Regex(@"\s+", RegexOptions.Compiled);
        private static readonly char[] SharedUrlTrimChars = { '.', ',', ';', '!', ')', ']', '"', '\'' };

        public string Url { get; private set; }
        public string Id { get; private set; }
        public string Title { get; private set; }
        public string CtaText { get; private set; }
        public string ClickUrl { get; private set; }
        public int? DurationSeconds { get; private set; }
        public int Weight { get; private set; }
        public AdContentType ContentType { get; private set; }
        public ClickBehavior? ClickBehavior { get; private set; }
        public AffiliateMetadata Affiliate { get; private set; }

        public int EffectiveWeight
        {
            get { return Weight; }
        }

        public UrlAdItem(
            string url,
            string id = null,
            string title = null,
            string ctaText = null,
            string clickUrl = null,
            int? durationSeconds = null,
            int weight = 1,
            AdContentType contentType = AdContentType.Auto,
            ClickBehavior? clickBehavior = null,
            AffiliateMetadata affiliate = null)
        {
            Url = url ?? string.Empty;
            Id = !string.IsNullOrWhiteSpace(id) ? id : GenerateStableId(Url);
            Title = title;
            CtaText = ctaText;
            ClickUrl = clickUrl;
            DurationSeconds = durationSeconds.HasValue
                ? Clamp(durationSeconds.Value, UrlAdsConfig.MinCloseDelaySeconds, UrlAdsConfig.MaxCloseDelaySeconds)
                : (int?)null;
            Weight = weight < 1 ? 1 : weight;
            ContentType = contentType;
            ClickBehavior = clickBehavior;
            Affiliate = affiliate;
        }

        public UrlAdItem Copy(
            string url = null,
            string id = null,
            string title = null,
            string ctaText = null,
            string clickUrl = null,
            int? durationSeconds = null,
            int? weight = null,
            AdContentType? contentType = null,
            ClickBehavior? clickBehavior = null,
            AffiliateMetadata affiliate = null,
            bool overrideClickUrl = false,
            bool overrideAffiliate = false)
        {
            return new UrlAdItem(
                url: url ?? Url,
                id: id ?? Id,
                title: title ?? Title,
                ctaText: ctaText ?? CtaText,
                clickUrl: overrideClickUrl ? clickUrl : (clickUrl ?? ClickUrl),
                durationSeconds: durationSeconds.HasValue ? durationSeconds : DurationSeconds,
                weight: weight.HasValue ? weight.Value : Weight,
                contentType: contentType.HasValue ? contentType.Value : ContentType,
                clickBehavior: clickBehavior.HasValue ? clickBehavior : ClickBehavior,
                affiliate: overrideAffiliate ? affiliate : (affiliate ?? Affiliate));
        }

        public static UrlAdItem FromUrl(string url)
        {
            return new UrlAdItem(url);
        }

        /// <summary>
        /// Creates an item from text copied with a marketplace or social app's share button,
        /// such as <c>Product name https://vt.tokopedia.com/t/...</c>.
        /// Returns null when <paramref name="text"/> contains no http(s) link.
        /// </summary>
        public static UrlAdItem FromSharedText(string text)
        {
            if (text == null) return null;
            Match match = SharedUrlRegex.Match(text);
            if (!match.Success) return null;

            string url = match.Value.TrimEnd(SharedUrlTrimChars);
            string withoutUrl = text.Remove(match.Index, match.Length).Insert(match.Index, " ");
            string collapsed = WhitespaceRegex.Replace(withoutUrl, " ").Trim();

            string title = null;
            for (int i = 0; i < collapsed.Length; i++)
            {
                if (char.IsLetterOrDigit(collapsed[i]))
                {
                    title = collapsed;
                    break;
                }
            }

            return new UrlAdItem(url: url, title: title);
        }

        public static string GenerateStableId(string url)
        {
            string trimmed = (url ?? string.Empty).Trim();
            uint hash = (uint)ComputeJavaStringHashCode(trimmed);
            return "ad_" + hash.ToString("x");
        }

        private static int ComputeJavaStringHashCode(string value)
        {
            unchecked
            {
                int h = 0;
                for (int i = 0; i < value.Length; i++)
                {
                    h = 31 * h + value[i];
                }
                return h;
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            UrlAdItem other = obj as UrlAdItem;
            if (other == null) return false;
            return string.Equals(Url, other.Url, StringComparison.Ordinal)
                && string.Equals(Id, other.Id, StringComparison.Ordinal)
                && string.Equals(Title, other.Title, StringComparison.Ordinal)
                && string.Equals(CtaText, other.CtaText, StringComparison.Ordinal)
                && string.Equals(ClickUrl, other.ClickUrl, StringComparison.Ordinal)
                && DurationSeconds == other.DurationSeconds
                && Weight == other.Weight
                && ContentType == other.ContentType
                && ClickBehavior == other.ClickBehavior
                && Equals(Affiliate, other.Affiliate);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int result = Url.GetHashCode();
                result = 31 * result + Id.GetHashCode();
                result = 31 * result + (Title != null ? Title.GetHashCode() : 0);
                result = 31 * result + (CtaText != null ? CtaText.GetHashCode() : 0);
                result = 31 * result + (ClickUrl != null ? ClickUrl.GetHashCode() : 0);
                result = 31 * result + (DurationSeconds.HasValue ? DurationSeconds.Value : 0);
                result = 31 * result + Weight;
                result = 31 * result + (int)ContentType;
                result = 31 * result + (ClickBehavior.HasValue ? (int)ClickBehavior.Value : 0);
                result = 31 * result + (Affiliate != null ? Affiliate.GetHashCode() : 0);
                return result;
            }
        }

        public override string ToString()
        {
            return "UrlAdItem(Id='" + Id + "', Url='" + Url + "', Title=" + Title
                + ", CtaText=" + CtaText + ", DurationSeconds=" + DurationSeconds
                + ", Weight=" + Weight + ", ContentType=" + ContentType
                + ", ClickBehavior=" + ClickBehavior + ", Affiliate=" + Affiliate + ")";
        }

        /// <summary>Fluent builder for constructing <see cref="UrlAdItem"/> with optional metadata.</summary>
        public sealed class Builder
        {
            private readonly string _url;
            private string _id;
            private string _title;
            private string _ctaText;
            private string _clickUrl;
            private int? _durationSeconds;
            private int _weight = 1;
            private AdContentType _contentType = AdContentType.Auto;
            private ClickBehavior? _clickBehavior;
            private AffiliateMetadata _affiliate;

            public Builder(string url)
            {
                _url = url;
            }

            public Builder Id(string id) { _id = id; return this; }
            public Builder Title(string title) { _title = title; return this; }
            public Builder CtaText(string ctaText) { _ctaText = ctaText; return this; }
            public Builder ClickUrl(string clickUrl) { _clickUrl = clickUrl; return this; }
            public Builder DurationSeconds(int? seconds) { _durationSeconds = seconds; return this; }
            public Builder Weight(int weight) { _weight = weight < 1 ? 1 : weight; return this; }
            public Builder ContentType(AdContentType type) { _contentType = type; return this; }
            public Builder ClickBehavior(ClickBehavior? behavior) { _clickBehavior = behavior; return this; }
            public Builder Affiliate(AffiliateMetadata metadata) { _affiliate = metadata; return this; }

            public UrlAdItem Build()
            {
                return new UrlAdItem(
                    url: _url,
                    id: !string.IsNullOrWhiteSpace(_id) ? _id : GenerateStableId(_url),
                    title: _title,
                    ctaText: _ctaText,
                    clickUrl: _clickUrl,
                    durationSeconds: _durationSeconds,
                    weight: _weight,
                    contentType: _contentType,
                    clickBehavior: _clickBehavior,
                    affiliate: _affiliate);
            }
        }
    }
}
