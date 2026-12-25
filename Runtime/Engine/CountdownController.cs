using System;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// Minimal scheduler abstraction so <see cref="CountdownController"/> can be verified deterministically.
    /// </summary>
    public interface ICountdownScheduler
    {
        void PostDelayed(Action action, long delayMillis);
        void RemoveCallbacks(Action action);
    }

    /// <summary>
    /// Pause/resume-aware countdown timer driven by monotonic <see cref="IUrlAdsClock"/>.
    /// Preserves remaining duration across pauses and prevents premature unlock before <see cref="Start"/>
    /// or re-locking after <see cref="UnlockImmediately"/>.
    /// </summary>
    public sealed class CountdownController
    {
        public const long TickIntervalMs = 50L;

        private readonly Action<long, long> _onTick;
        private readonly Action _onUnlocked;
        private readonly IUrlAdsClock _clock;
        private readonly ICountdownScheduler _scheduler;
        private readonly Action _tickAction;

        private long _totalMillis;
        private long _remainingMillis;
        private long _lastTickRealtimeMs;
        private bool _started;
        private bool _running;
        private bool _unlocked;

        public bool IsUnlocked { get { return _unlocked; } }
        public bool IsStarted { get { return _started; } }
        public bool IsLocked { get { return !_unlocked; } }
        public long TotalMillisSnapshot { get { return _totalMillis; } }

        public long RemainingMillisSnapshot
        {
            get
            {
                if (_unlocked) return 0L;
                if (!_started) return _totalMillis;
                if (!_running) return _remainingMillis;
                long elapsed = _clock.ElapsedRealtimeMillis() - _lastTickRealtimeMs;
                if (elapsed < 0L) elapsed = 0L;
                long rem = _remainingMillis - elapsed;
                return rem < 0L ? 0L : rem;
            }
        }

        public CountdownController(
            Action<long, long> onTick,
            Action onUnlocked,
            IUrlAdsClock clock = null,
            ICountdownScheduler scheduler = null)
        {
            _onTick = onTick ?? delegate { };
            _onUnlocked = onUnlocked ?? delegate { };
            _clock = clock ?? SystemElapsedClock.Instance;
            _scheduler = scheduler;
            _tickAction = Tick;
        }

        public void Start(int delaySeconds)
        {
            if (_unlocked || _started) return;

            int clamped = delaySeconds;
            if (clamped < UrlAdsConfig.MinCloseDelaySeconds) clamped = UrlAdsConfig.MinCloseDelaySeconds;
            if (clamped > UrlAdsConfig.MaxCloseDelaySeconds) clamped = UrlAdsConfig.MaxCloseDelaySeconds;

            _started = true;
            _totalMillis = clamped * 1000L;
            _remainingMillis = _totalMillis;

            if (_totalMillis <= 0L)
            {
                UnlockImmediately();
                return;
            }

            _running = true;
            _lastTickRealtimeMs = _clock.ElapsedRealtimeMillis();
            _onTick(_remainingMillis, _totalMillis);
            if (_scheduler != null)
            {
                _scheduler.RemoveCallbacks(_tickAction);
                _scheduler.PostDelayed(_tickAction, TickIntervalMs);
            }
        }

        /// <summary>Manual frame tick hook for Unity MonoBehaviour Update loops.</summary>
        public void Step()
        {
            Tick();
        }

        public void Pause()
        {
            if (!_started || !_running || _unlocked) return;
            long now = _clock.ElapsedRealtimeMillis();
            long elapsed = now - _lastTickRealtimeMs;
            if (elapsed < 0L) elapsed = 0L;
            _remainingMillis = Math.Max(0L, _remainingMillis - elapsed);
            _running = false;
            if (_scheduler != null)
            {
                _scheduler.RemoveCallbacks(_tickAction);
            }
        }

        public void Resume()
        {
            if (!_started || _unlocked || _running) return;
            if (_remainingMillis <= 0L)
            {
                UnlockImmediately();
                return;
            }
            _running = true;
            _lastTickRealtimeMs = _clock.ElapsedRealtimeMillis();
            _onTick(_remainingMillis, _totalMillis);
            if (_scheduler != null)
            {
                _scheduler.RemoveCallbacks(_tickAction);
                _scheduler.PostDelayed(_tickAction, TickIntervalMs);
            }
        }

        public void UnlockImmediately()
        {
            if (_unlocked) return;
            _unlocked = true;
            _running = false;
            _remainingMillis = 0L;
            if (_scheduler != null)
            {
                _scheduler.RemoveCallbacks(_tickAction);
            }
            _onUnlocked();
        }

        public void RestoreState(long savedRemainingMillis, long savedTotalMillis, bool wasStarted, bool wasUnlocked)
        {
            if (_scheduler != null)
            {
                _scheduler.RemoveCallbacks(_tickAction);
            }
            _running = false;
            _totalMillis = savedTotalMillis < 0L ? 0L : savedTotalMillis;
            _started = wasStarted;

            if (wasUnlocked)
            {
                _unlocked = true;
                _remainingMillis = 0L;
                _onUnlocked();
                return;
            }

            if (wasStarted)
            {
                long clamped = savedRemainingMillis;
                if (clamped < 0L) clamped = 0L;
                if (clamped > _totalMillis) clamped = _totalMillis;
                _remainingMillis = clamped;
                if (_remainingMillis <= 0L)
                {
                    UnlockImmediately();
                }
                else
                {
                    _unlocked = false;
                    _onTick(_remainingMillis, _totalMillis);
                }
            }
        }

        public void Stop()
        {
            _running = false;
            if (_scheduler != null)
            {
                _scheduler.RemoveCallbacks(_tickAction);
            }
        }

        private void Tick()
        {
            if (!_started || !_running || _unlocked) return;
            long now = _clock.ElapsedRealtimeMillis();
            long elapsed = now - _lastTickRealtimeMs;
            if (elapsed < 0L) elapsed = 0L;
            _lastTickRealtimeMs = now;
            _remainingMillis = Math.Max(0L, _remainingMillis - elapsed);

            if (_remainingMillis <= 0L)
            {
                UnlockImmediately();
            }
            else
            {
                _onTick(_remainingMillis, _totalMillis);
                if (_scheduler != null)
                {
                    _scheduler.PostDelayed(_tickAction, TickIntervalMs);
                }
            }
        }
    }
}
