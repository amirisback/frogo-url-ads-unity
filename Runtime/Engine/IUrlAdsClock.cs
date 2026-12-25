using System.Diagnostics;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// Monotonic time source abstraction for deterministic unit testing.
    /// </summary>
    public interface IUrlAdsClock
    {
        long ElapsedRealtimeMillis();
    }

    /// <summary>
    /// Process-monotonic clock backed by <see cref="Stopwatch"/>.
    /// </summary>
    public sealed class SystemElapsedClock : IUrlAdsClock
    {
        public static readonly SystemElapsedClock Instance = new SystemElapsedClock();
        private static readonly Stopwatch Timer = Stopwatch.StartNew();

        private SystemElapsedClock() { }

        public long ElapsedRealtimeMillis()
        {
            return Timer.ElapsedMilliseconds;
        }
    }
}
