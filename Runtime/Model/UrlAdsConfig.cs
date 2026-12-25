using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Immutable SDK configuration produced via <see cref="Builder"/>.
    /// Enforces Better Ads compliance by clamping <see cref="DefaultCloseDelaySeconds"/> to <c>0..5</c> seconds
    /// and defaults to HTTPS-only (<see cref="AllowHttp"/> = false).
    /// </summary>
    public sealed class UrlAdsConfig
    {
        public const int MinCloseDelaySeconds = 0;
        public const int MaxCloseDelaySeconds = 5;
        public const int DefaultCloseDelaySecondsValue = 3;

        public const long MinLoadTimeoutMillis = 3000L;
        public const long MaxLoadTimeoutMillis = 30000L;
        public const long DefaultLoadTimeoutMillisValue = 10000L;

        public const int MinFallbackAttemptsLimit = 0;
        public const int MaxFallbackAttemptsLimit = 5;
        public const int DefaultMaxFallbackAttemptsValue = 2;

        public ReadOnlyCollection<UrlAdItem> AdSources { get; private set; }
        public RotationStrategy RotationStrategy { get; private set; }
        public int DefaultCloseDelaySeconds { get; private set; }
        public long LoadTimeoutMillis { get; private set; }
        public int MaxFallbackAttempts { get; private set; }
        public int CooldownSeconds { get; private set; }
        public int? MaxImpressionsPerSession { get; private set; }
        public bool AllowHttp { get; private set; }
        public ClickBehavior ClickBehavior { get; private set; }
        public HashSet<string> AllowedDomains { get; private set; }
        public HashSet<string> BlockedDomains { get; private set; }
        public bool EnableDebugLogging { get; private set; }

        private UrlAdsConfig(
            IList<UrlAdItem> adSources,
            RotationStrategy rotationStrategy,
            int defaultCloseDelaySeconds,
            long loadTimeoutMillis,
            int maxFallbackAttempts,
            int cooldownSeconds,
            int? maxImpressionsPerSession,
            bool allowHttp,
            ClickBehavior clickBehavior,
            HashSet<string> allowedDomains,
            HashSet<string> blockedDomains,
            bool enableDebugLogging)
        {
            AdSources = new ReadOnlyCollection<UrlAdItem>(adSources);
            RotationStrategy = rotationStrategy;
            DefaultCloseDelaySeconds = defaultCloseDelaySeconds;
            LoadTimeoutMillis = loadTimeoutMillis;
            MaxFallbackAttempts = maxFallbackAttempts;
            CooldownSeconds = cooldownSeconds;
            MaxImpressionsPerSession = maxImpressionsPerSession;
            AllowHttp = allowHttp;
            ClickBehavior = clickBehavior;
            AllowedDomains = allowedDomains;
            BlockedDomains = blockedDomains;
            EnableDebugLogging = enableDebugLogging;
        }

        /// <summary>Resolves the effective close delay for <paramref name="item"/>, clamped to <c>0..5</c>s.</summary>
        public int ResolveCloseDelaySeconds(UrlAdItem item)
        {
            int requested = (item != null && item.DurationSeconds.HasValue)
                ? item.DurationSeconds.Value
                : DefaultCloseDelaySeconds;
            return ClampInt(requested, MinCloseDelaySeconds, MaxCloseDelaySeconds);
        }

        /// <summary>Resolves the effective click behavior for <paramref name="item"/>.</summary>
        public ClickBehavior ResolveClickBehavior(UrlAdItem item)
        {
            if (item != null && item.ClickBehavior.HasValue)
            {
                return item.ClickBehavior.Value;
            }
            return ClickBehavior;
        }

        public static HashSet<string> NormalizeDomains(IEnumerable<string> domains)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (domains == null) return result;

            foreach (string raw in domains)
            {
                if (raw == null) continue;
                string normalized = raw.Trim().ToLowerInvariant();
                if (normalized.StartsWith("*.", StringComparison.Ordinal))
                {
                    normalized = normalized.Substring(2);
                }
                normalized = normalized.Trim('.');
                if (normalized.Length > 0)
                {
                    result.Add(normalized);
                }
            }
            return result;
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static long ClampLong(long value, long min, long max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>Fluent builder for <see cref="UrlAdsConfig"/>.</summary>
        public sealed class Builder
        {
            private List<UrlAdItem> _adSources = new List<UrlAdItem>();
            private List<string> _urls = new List<string>();
            private Model.RotationStrategy _rotationStrategy = Model.RotationStrategy.Sequential;
            private int _defaultCloseDelaySeconds = DefaultCloseDelaySecondsValue;
            private long _loadTimeoutMillis = DefaultLoadTimeoutMillisValue;
            private int _maxFallbackAttempts = DefaultMaxFallbackAttemptsValue;
            private int _cooldownSeconds;
            private int? _maxImpressionsPerSession;
            private bool _allowHttp;
            private Model.ClickBehavior _clickBehavior = Model.ClickBehavior.ExternalBrowser;
            private IEnumerable<string> _allowedDomains;
            private IEnumerable<string> _blockedDomains;
            private bool _enableDebugLogging;

            public Builder AdSources(IEnumerable<UrlAdItem> items)
            {
                _adSources = new List<UrlAdItem>();
                if (items != null) _adSources.AddRange(items);
                return this;
            }

            public Builder Urls(IEnumerable<string> urls)
            {
                _urls = new List<string>();
                if (urls != null) _urls.AddRange(urls);
                return this;
            }

            public Builder RotationStrategy(Model.RotationStrategy strategy) { _rotationStrategy = strategy; return this; }
            public Builder DefaultCloseDelaySeconds(int seconds) { _defaultCloseDelaySeconds = seconds; return this; }
            public Builder LoadTimeoutMillis(long millis) { _loadTimeoutMillis = millis; return this; }
            public Builder MaxFallbackAttempts(int attempts) { _maxFallbackAttempts = attempts; return this; }
            public Builder CooldownSeconds(int seconds) { _cooldownSeconds = seconds; return this; }
            public Builder MaxImpressionsPerSession(int? max) { _maxImpressionsPerSession = max; return this; }
            public Builder AllowHttp(bool allow) { _allowHttp = allow; return this; }
            public Builder ClickBehavior(Model.ClickBehavior behavior) { _clickBehavior = behavior; return this; }
            public Builder AllowedDomains(IEnumerable<string> domains) { _allowedDomains = domains; return this; }
            public Builder BlockedDomains(IEnumerable<string> domains) { _blockedDomains = domains; return this; }
            public Builder EnableDebugLogging(bool enable) { _enableDebugLogging = enable; return this; }

            public UrlAdsConfig Build()
            {
                List<UrlAdItem> merged = new List<UrlAdItem>(_adSources.Count + _urls.Count);
                for (int i = 0; i < _adSources.Count; i++)
                {
                    UrlAdItem item = _adSources[i];
                    if (item != null)
                    {
                        merged.Add(item.Copy(weight: item.EffectiveWeight));
                    }
                }
                for (int i = 0; i < _urls.Count; i++)
                {
                    if (_urls[i] != null)
                    {
                        merged.Add(UrlAdItem.FromUrl(_urls[i]));
                    }
                }

                int? maxImp = (_maxImpressionsPerSession.HasValue && _maxImpressionsPerSession.Value > 0)
                    ? _maxImpressionsPerSession
                    : null;

                return new UrlAdsConfig(
                    adSources: merged,
                    rotationStrategy: _rotationStrategy,
                    defaultCloseDelaySeconds: ClampInt(_defaultCloseDelaySeconds, MinCloseDelaySeconds, MaxCloseDelaySeconds),
                    loadTimeoutMillis: ClampLong(_loadTimeoutMillis, MinLoadTimeoutMillis, MaxLoadTimeoutMillis),
                    maxFallbackAttempts: ClampInt(_maxFallbackAttempts, MinFallbackAttemptsLimit, MaxFallbackAttemptsLimit),
                    cooldownSeconds: _cooldownSeconds < 0 ? 0 : _cooldownSeconds,
                    maxImpressionsPerSession: maxImp,
                    allowHttp: _allowHttp,
                    clickBehavior: _clickBehavior,
                    allowedDomains: NormalizeDomains(_allowedDomains),
                    blockedDomains: NormalizeDomains(_blockedDomains),
                    enableDebugLogging: _enableDebugLogging);
            }
        }
    }
}
