namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Defines how the SDK selects the next ad candidate from the sanitized source pool.
    /// </summary>
    public enum RotationStrategy
    {
        /// <summary>Iterates through valid ad items in insertion order and wraps around.</summary>
        Sequential,

        /// <summary>Selects uniformly at random while avoiding consecutive repeats when pool size &gt; 1.</summary>
        Random,

        /// <summary>Selects probabilistically based on each <see cref="UrlAdItem.Weight"/>.</summary>
        Weighted
    }
}
