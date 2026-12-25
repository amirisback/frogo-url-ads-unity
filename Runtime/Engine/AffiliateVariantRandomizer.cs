using System;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>5 full-screen UI variations for Shopee / marketplace affiliate interstitial ads.</summary>
    public enum ShopeeCardVariant
    {
        FullbleedScrim,
        FloatingGlassCard,
        SplitDockCompact,
        PlayableScratchReveal,
        PlayableGiftPicker
    }

    /// <summary>5 full-screen UI variations for Google Play Store interstitial ads.</summary>
    public enum PlayStoreCardVariant
    {
        AmbientCenterIcon,
        PlayStoreListing,
        EmeraldAccentCard,
        PlayableTapRhythm,
        PlayableTrySlider
    }

    /// <summary>5 full-screen UI variations for Social / Creator / Tokopedia Store promo ads.</summary>
    public enum SocialCardVariant
    {
        SpotlightCreatorHero,
        FloatingCreatorCard,
        CreatorShowcaseSheet,
        PlayableLikeBurst,
        PlayableQuizPoll
    }

    /// <summary>
    /// Thread-safe random variant picker that prevents showing the same UI variation twice in a row.
    /// </summary>
    public static class AffiliateVariantRandomizer
    {
        private static readonly object LockObj = new object();
        private static readonly Random DefaultRandom = new Random();
        private static readonly ShopeeCardVariant[] ShopeeValues = (ShopeeCardVariant[])Enum.GetValues(typeof(ShopeeCardVariant));
        private static readonly PlayStoreCardVariant[] PlayStoreValues = (PlayStoreCardVariant[])Enum.GetValues(typeof(PlayStoreCardVariant));
        private static readonly SocialCardVariant[] SocialValues = (SocialCardVariant[])Enum.GetValues(typeof(SocialCardVariant));

        private static int _lastShopeeIndex = -1;
        private static int _lastPlayStoreIndex = -1;
        private static int _lastSocialIndex = -1;

        public static ShopeeCardVariant? ForcedShopeeVariantForTesting;
        public static PlayStoreCardVariant? ForcedPlayStoreVariantForTesting;
        public static SocialCardVariant? ForcedSocialVariantForTesting;

        public static ShopeeCardVariant NextShopeeVariant(Random random = null)
        {
            if (ForcedShopeeVariantForTesting.HasValue) return ForcedShopeeVariantForTesting.Value;
            lock (LockObj)
            {
                int nextIndex = PickNonRepeatingIndex(ShopeeValues.Length, _lastShopeeIndex, random ?? DefaultRandom);
                _lastShopeeIndex = nextIndex;
                return ShopeeValues[nextIndex];
            }
        }

        public static PlayStoreCardVariant NextPlayStoreVariant(Random random = null)
        {
            if (ForcedPlayStoreVariantForTesting.HasValue) return ForcedPlayStoreVariantForTesting.Value;
            lock (LockObj)
            {
                int nextIndex = PickNonRepeatingIndex(PlayStoreValues.Length, _lastPlayStoreIndex, random ?? DefaultRandom);
                _lastPlayStoreIndex = nextIndex;
                return PlayStoreValues[nextIndex];
            }
        }

        public static SocialCardVariant NextSocialVariant(Random random = null)
        {
            if (ForcedSocialVariantForTesting.HasValue) return ForcedSocialVariantForTesting.Value;
            lock (LockObj)
            {
                int nextIndex = PickNonRepeatingIndex(SocialValues.Length, _lastSocialIndex, random ?? DefaultRandom);
                _lastSocialIndex = nextIndex;
                return SocialValues[nextIndex];
            }
        }

        public static void ResetForTesting()
        {
            ForcedShopeeVariantForTesting = null;
            ForcedPlayStoreVariantForTesting = null;
            ForcedSocialVariantForTesting = null;
            lock (LockObj)
            {
                _lastShopeeIndex = -1;
                _lastPlayStoreIndex = -1;
                _lastSocialIndex = -1;
            }
        }

        private static int PickNonRepeatingIndex(int size, int lastIndex, Random random)
        {
            if (size <= 1) return 0;
            if (lastIndex < 0 || lastIndex >= size)
            {
                return random.Next(size);
            }
            int offset = 1 + random.Next(size - 1);
            return (lastIndex + offset) % size;
        }
    }
}
