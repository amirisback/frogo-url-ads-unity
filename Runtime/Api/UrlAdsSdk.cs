using System;
using System.Collections.Generic;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Api
{
    /// <summary>
    /// Primary static entry point for configuring and managing the Frogo URL Ads Unity SDK.
    /// Call <see cref="Initialize"/> once at startup before creating/loading ads.
    /// </summary>
    public static class UrlAdsSdk
    {
        public static void Initialize(UrlAdsConfig config, bool useNativeAndroidBridge = true)
        {
            UrlAdsRuntime.Initialize(config, useNativeAndroidBridge);
        }

        public static void Initialize(Action<UrlAdsConfig.Builder> configure, bool useNativeAndroidBridge = true)
        {
            UrlAdsConfig.Builder builder = new UrlAdsConfig.Builder();
            if (configure != null)
            {
                configure(builder);
            }
            Initialize(builder.Build(), useNativeAndroidBridge);
        }

        public static bool IsInitialized()
        {
            return UrlAdsRuntime.IsInitialized();
        }

        /// <summary>
        /// Atomically replaces the active ad pool at runtime (e.g., after Remote Config fetch).
        /// All items are sanitized through the active <see cref="UrlAdsConfig"/> security rules.
        /// </summary>
        public static void UpdateSources(IEnumerable<UrlAdItem> items)
        {
            UrlAdsRuntime.UpdateSources(items);
        }

        public static void UpdateUrls(IEnumerable<string> urls)
        {
            List<UrlAdItem> items = new List<UrlAdItem>();
            if (urls != null)
            {
                foreach (string url in urls)
                {
                    if (url != null) items.Add(UrlAdItem.FromUrl(url));
                }
            }
            UpdateSources(items);
        }

        /// <summary>Resets in-memory session impression count and cooldown timer.</summary>
        public static void ResetSessionFrequencyCap()
        {
            UrlAdsRuntime.ResetSessionFrequencyCap();
        }

        /// <summary>Returns the number of valid sanitized ad sources currently in the pool.</summary>
        public static int GetActiveSourceCount()
        {
            return UrlAdsRuntime.CurrentSanitizedPool().Count;
        }

        /// <summary>Returns the number of impressions displayed during the current app session.</summary>
        public static int GetSessionImpressionCount()
        {
            return UrlAdsRuntime.FrequencyCapManager.GetImpressionsInSession();
        }

        /// <summary>Returns remaining cooldown duration in milliseconds, or <c>0</c> if ready.</summary>
        public static long GetRemainingCooldownMillis()
        {
            UrlAdsConfig config = UrlAdsRuntime.CurrentConfig();
            if (config == null) return 0L;
            return UrlAdsRuntime.FrequencyCapManager.GetRemainingCooldownMillis(config);
        }
    }
}
