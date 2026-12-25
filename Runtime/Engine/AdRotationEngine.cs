using System;
using System.Collections.Generic;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// Thread-safe candidate rotation engine supporting
    /// <see cref="RotationStrategy.Sequential"/>, <see cref="RotationStrategy.Random"/>,
    /// and <see cref="RotationStrategy.Weighted"/>.
    /// </summary>
    public sealed class AdRotationEngine
    {
        private readonly object _lock = new object();
        private readonly Func<int, int> _nextInt;
        private readonly Func<long, long> _nextLong;
        private int _sequentialCursor;
        private string _lastSelectedId;

        public AdRotationEngine()
            : this(new Random())
        {
        }

        public AdRotationEngine(Random random)
        {
            Random rng = random ?? new Random();
            _nextInt = delegate(int max) { return rng.Next(max); };
            _nextLong = delegate(long max)
            {
                if (max <= int.MaxValue) return rng.Next((int)max);
                byte[] buf = new byte[8];
                rng.NextBytes(buf);
                long raw = BitConverter.ToInt64(buf, 0) & long.MaxValue;
                return raw % max;
            };
        }

        public AdRotationEngine(Func<int, int> nextInt, Func<long, long> nextLong = null)
        {
            _nextInt = nextInt ?? delegate(int max) { return 0; };
            _nextLong = nextLong ?? delegate(long max) { return _nextInt((int)Math.Min(max, int.MaxValue)); };
        }

        public UrlAdItem SelectNext(
            IList<UrlAdItem> items,
            RotationStrategy strategy,
            ISet<string> excludeIds = null)
        {
            if (items == null || items.Count == 0) return null;

            lock (_lock)
            {
                UrlAdItem selected;
                switch (strategy)
                {
                    case RotationStrategy.Sequential:
                        selected = SelectSequential(items, excludeIds);
                        break;
                    case RotationStrategy.Random:
                        selected = SelectRandom(items, excludeIds);
                        break;
                    case RotationStrategy.Weighted:
                        selected = SelectWeighted(items, excludeIds);
                        break;
                    default:
                        selected = SelectSequential(items, excludeIds);
                        break;
                }

                if (selected != null)
                {
                    _lastSelectedId = selected.Id;
                }
                return selected;
            }
        }

        public void Reset()
        {
            lock (_lock)
            {
                _sequentialCursor = 0;
                _lastSelectedId = null;
            }
        }

        private UrlAdItem SelectSequential(IList<UrlAdItem> items, ISet<string> excludeIds)
        {
            int size = items.Count;
            int start = ((_sequentialCursor % size) + size) % size;
            for (int offset = 0; offset < size; offset++)
            {
                int index = (start + offset) % size;
                UrlAdItem candidate = items[index];
                if (excludeIds == null || !excludeIds.Contains(candidate.Id))
                {
                    _sequentialCursor = (index + 1) % size;
                    return candidate;
                }
            }
            return null;
        }

        private UrlAdItem SelectRandom(IList<UrlAdItem> items, ISet<string> excludeIds)
        {
            List<UrlAdItem> eligible = FilterEligible(items, excludeIds);
            if (eligible.Count == 0) return null;
            if (eligible.Count == 1) return eligible[0];

            List<UrlAdItem> nonRepeating = new List<UrlAdItem>(eligible.Count);
            for (int i = 0; i < eligible.Count; i++)
            {
                if (!string.Equals(eligible[i].Id, _lastSelectedId, StringComparison.Ordinal))
                {
                    nonRepeating.Add(eligible[i]);
                }
            }
            List<UrlAdItem> pool = nonRepeating.Count > 0 ? nonRepeating : eligible;
            int idx = _nextInt(pool.Count);
            if (idx < 0) idx = 0;
            if (idx >= pool.Count) idx = pool.Count - 1;
            return pool[idx];
        }

        private UrlAdItem SelectWeighted(IList<UrlAdItem> items, ISet<string> excludeIds)
        {
            List<UrlAdItem> eligible = FilterEligible(items, excludeIds);
            if (eligible.Count == 0) return null;
            if (eligible.Count == 1) return eligible[0];

            long totalWeight = 0L;
            for (int i = 0; i < eligible.Count; i++)
            {
                int w = eligible[i].Weight < 1 ? 1 : eligible[i].Weight;
                totalWeight += w;
            }
            if (totalWeight <= 0L) return eligible[0];

            long target = _nextLong(totalWeight);
            if (target < 0L) target = 0L;
            if (target >= totalWeight) target = totalWeight - 1L;

            long cumulative = 0L;
            for (int i = 0; i < eligible.Count; i++)
            {
                int w = eligible[i].Weight < 1 ? 1 : eligible[i].Weight;
                cumulative += w;
                if (cumulative > target)
                {
                    return eligible[i];
                }
            }
            return eligible[eligible.Count - 1];
        }

        private static List<UrlAdItem> FilterEligible(IList<UrlAdItem> items, ISet<string> excludeIds)
        {
            List<UrlAdItem> eligible = new List<UrlAdItem>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                UrlAdItem item = items[i];
                if (excludeIds == null || !excludeIds.Contains(item.Id))
                {
                    eligible.Add(item);
                }
            }
            return eligible;
        }
    }
}
