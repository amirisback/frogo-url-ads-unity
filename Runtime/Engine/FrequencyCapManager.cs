using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// In-memory frequency cap and cooldown manager backed by a monotonic <see cref="IUrlAdsClock"/>.
    /// </summary>
    public sealed class FrequencyCapManager
    {
        public sealed class CheckResult
        {
            public bool IsAllowed { get; private set; }
            public string Reason { get; private set; }
            public long RemainingCooldownMillis { get; private set; }

            private CheckResult(bool isAllowed, string reason, long remainingCooldownMillis)
            {
                IsAllowed = isAllowed;
                Reason = reason;
                RemainingCooldownMillis = remainingCooldownMillis;
            }

            public static readonly CheckResult Allowed = new CheckResult(true, null, 0L);

            public static CheckResult Capped(string reason, long remainingCooldownMillis)
            {
                return new CheckResult(false, reason, remainingCooldownMillis);
            }
        }

        private readonly object _lock = new object();
        private readonly IUrlAdsClock _clock;
        private int _impressionsInSession;
        private long? _lastDismissedAtMs;

        public FrequencyCapManager(IUrlAdsClock clock = null)
        {
            _clock = clock ?? SystemElapsedClock.Instance;
        }

        public CheckResult CheckEligibility(UrlAdsConfig config)
        {
            lock (_lock)
            {
                int? maxImpressions = config.MaxImpressionsPerSession;
                if (maxImpressions.HasValue && _impressionsInSession >= maxImpressions.Value)
                {
                    return CheckResult.Capped(
                        "Session impression limit reached (" + _impressionsInSession + "/" + maxImpressions.Value + ")",
                        0L);
                }

                int cooldownSeconds = config.CooldownSeconds;
                if (cooldownSeconds > 0 && _lastDismissedAtMs.HasValue)
                {
                    long cooldownMillis = cooldownSeconds * 1000L;
                    long elapsed = _clock.ElapsedRealtimeMillis() - _lastDismissedAtMs.Value;
                    if (elapsed < 0L) elapsed = 0L;
                    if (elapsed < cooldownMillis)
                    {
                        long remaining = cooldownMillis - elapsed;
                        return CheckResult.Capped(
                            "Cooldown active (" + remaining + "ms remaining)",
                            remaining);
                    }
                }

                return CheckResult.Allowed;
            }
        }

        public void RecordImpression()
        {
            lock (_lock)
            {
                _impressionsInSession += 1;
            }
        }

        public void RecordDismissal()
        {
            lock (_lock)
            {
                _lastDismissedAtMs = _clock.ElapsedRealtimeMillis();
            }
        }

        public int GetImpressionsInSession()
        {
            lock (_lock)
            {
                return _impressionsInSession;
            }
        }

        public long GetRemainingCooldownMillis(UrlAdsConfig config)
        {
            lock (_lock)
            {
                int cooldownSeconds = config.CooldownSeconds;
                if (!_lastDismissedAtMs.HasValue || cooldownSeconds <= 0) return 0L;
                long cooldownMillis = cooldownSeconds * 1000L;
                long elapsed = _clock.ElapsedRealtimeMillis() - _lastDismissedAtMs.Value;
                if (elapsed < 0L) elapsed = 0L;
                long remaining = cooldownMillis - elapsed;
                return remaining < 0L ? 0L : remaining;
            }
        }

        public void Reset()
        {
            lock (_lock)
            {
                _impressionsInSession = 0;
                _lastDismissedAtMs = null;
            }
        }
    }
}
