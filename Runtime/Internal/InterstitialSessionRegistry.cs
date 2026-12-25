using System;
using System.Collections.Generic;
using System.Threading;
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Engine;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Internal
{
    public sealed class InterstitialSession
    {
        private int _attachedToView;
        private int _impressionDispatched;
        private int _dismissedDispatched;

        public string Token { get; private set; }
        public UrlAdItem AdItem { get; private set; }
        public string ResolvedUrl { get; private set; }
        public AdContentType ResolvedContentType { get; private set; }
        public UrlAdsConfig ConfigSnapshot { get; private set; }
        public IUrlInterstitialShowCallback ShowCallback { get; private set; }
        public long CreatedAtRealtimeMs { get; private set; }
        public Action OnShowedInternal { get; private set; }
        public Action OnDismissedInternal { get; private set; }

        public bool IsAttached
        {
            get { return Interlocked.CompareExchange(ref _attachedToView, 0, 0) == 1; }
        }

        public bool IsImpressionDispatched
        {
            get { return Interlocked.CompareExchange(ref _impressionDispatched, 0, 0) == 1; }
        }

        internal InterstitialSession(
            string token,
            UrlAdItem adItem,
            string resolvedUrl,
            AdContentType resolvedContentType,
            UrlAdsConfig configSnapshot,
            IUrlInterstitialShowCallback showCallback,
            long createdAtRealtimeMs,
            Action onShowedInternal,
            Action onDismissedInternal)
        {
            Token = token;
            AdItem = adItem;
            ResolvedUrl = resolvedUrl;
            ResolvedContentType = resolvedContentType;
            ConfigSnapshot = configSnapshot;
            ShowCallback = showCallback;
            CreatedAtRealtimeMs = createdAtRealtimeMs;
            OnShowedInternal = onShowedInternal ?? delegate { };
            OnDismissedInternal = onDismissedInternal ?? delegate { };
        }

        internal void MarkAttached()
        {
            Interlocked.Exchange(ref _attachedToView, 1);
        }

        public bool TryMarkImpressionDispatched()
        {
            return Interlocked.CompareExchange(ref _impressionDispatched, 1, 0) == 0;
        }

        public bool TryMarkDismissedDispatched()
        {
            return Interlocked.CompareExchange(ref _dismissedDispatched, 1, 0) == 0;
        }
    }

    /// <summary>
    /// In-memory registry handing off active interstitial sessions via opaque UUID tokens
    /// so UI surfaces never hold raw mutable state or leaked host references.
    /// </summary>
    public sealed class InterstitialSessionRegistry
    {
        public const long DefaultOrphanTtlMillis = 60000L;

        private readonly object _lock = new object();
        private readonly Dictionary<string, InterstitialSession> _sessions =
            new Dictionary<string, InterstitialSession>(StringComparer.Ordinal);
        private readonly IUrlAdsClock _clock;
        private readonly long _orphanTtlMillis;

        private bool _displayActive;
        private long? _displayAcquiredAtMs;

        public InterstitialSessionRegistry(IUrlAdsClock clock = null, long orphanTtlMillis = DefaultOrphanTtlMillis)
        {
            _clock = clock ?? SystemElapsedClock.Instance;
            _orphanTtlMillis = orphanTtlMillis;
        }

        public bool IsShowing
        {
            get
            {
                lock (_lock)
                {
                    SweepOrphansLocked();
                    return _displayActive;
                }
            }
        }

        public bool TryAcquireDisplay()
        {
            lock (_lock)
            {
                SweepOrphansLocked();
                if (_displayActive) return false;
                _displayActive = true;
                _displayAcquiredAtMs = _clock.ElapsedRealtimeMillis();
                return true;
            }
        }

        public void ReleaseDisplay()
        {
            lock (_lock)
            {
                _displayActive = false;
                _displayAcquiredAtMs = null;
            }
        }

        public InterstitialSession Register(
            UrlAdItem adItem,
            string resolvedUrl,
            AdContentType resolvedContentType,
            UrlAdsConfig configSnapshot,
            IUrlInterstitialShowCallback showCallback,
            Action onShowedInternal = null,
            Action onDismissedInternal = null)
        {
            lock (_lock)
            {
                SweepOrphansLocked();
                string token = Guid.NewGuid().ToString("D");
                InterstitialSession session = new InterstitialSession(
                    token: token,
                    adItem: adItem,
                    resolvedUrl: resolvedUrl,
                    resolvedContentType: resolvedContentType,
                    configSnapshot: configSnapshot,
                    showCallback: showCallback,
                    createdAtRealtimeMs: _clock.ElapsedRealtimeMillis(),
                    onShowedInternal: onShowedInternal,
                    onDismissedInternal: onDismissedInternal);
                _sessions[token] = session;
                _displayAcquiredAtMs = null;
                return session;
            }
        }

        public InterstitialSession Get(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            lock (_lock)
            {
                InterstitialSession session;
                return _sessions.TryGetValue(token, out session) ? session : null;
            }
        }

        public InterstitialSession MarkAttached(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            lock (_lock)
            {
                InterstitialSession session;
                if (!_sessions.TryGetValue(token, out session)) return null;
                session.MarkAttached();
                return session;
            }
        }

        public InterstitialSession Remove(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            lock (_lock)
            {
                InterstitialSession session;
                if (!_sessions.TryGetValue(token, out session)) return null;
                _sessions.Remove(token);
                return session;
            }
        }

        public int SweepOrphans()
        {
            lock (_lock)
            {
                return SweepOrphansLocked();
            }
        }

        public int ActiveSessionCount()
        {
            lock (_lock)
            {
                return _sessions.Count;
            }
        }

        public void ClearAll()
        {
            lock (_lock)
            {
                _sessions.Clear();
                _displayActive = false;
                _displayAcquiredAtMs = null;
            }
        }

        private int SweepOrphansLocked()
        {
            long now = _clock.ElapsedRealtimeMillis();
            List<string> expiredKeys = null;

            foreach (KeyValuePair<string, InterstitialSession> entry in _sessions)
            {
                InterstitialSession session = entry.Value;
                long age = now - session.CreatedAtRealtimeMs;
                if (!session.IsAttached && age >= _orphanTtlMillis)
                {
                    if (expiredKeys == null) expiredKeys = new List<string>();
                    expiredKeys.Add(entry.Key);
                }
            }

            int removedCount = 0;
            if (expiredKeys != null)
            {
                for (int i = 0; i < expiredKeys.Count; i++)
                {
                    _sessions.Remove(expiredKeys[i]);
                    removedCount++;
                }
            }

            bool hasFreshPendingDisplay = _displayAcquiredAtMs.HasValue
                && (now - _displayAcquiredAtMs.Value) < _orphanTtlMillis;

            if (_sessions.Count == 0 && !hasFreshPendingDisplay && (removedCount > 0 || _displayAcquiredAtMs.HasValue))
            {
                _displayActive = false;
                _displayAcquiredAtMs = null;
            }

            return removedCount;
        }
    }
}
