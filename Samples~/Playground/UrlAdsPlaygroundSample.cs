#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Model;
using UnityEngine;

namespace Frogobox.UrlAds.Samples
{
    /// <summary>
    /// Example MonoBehaviour demonstrating Frogo URL Ads initialization, CSV import,
    /// Tokopedia/TikTok shared-text parsing, security sanitization, and load/show lifecycle.
    /// </summary>
    public sealed class UrlAdsPlaygroundSample : MonoBehaviour
    {
        [Tooltip("Optional TextAsset containing a Shopee or TikTok Affiliate CSV export.")]
        public TextAsset AffiliateCsvAsset;

        private UrlInterstitialAd _interstitial;

        private void Start()
        {
            List<UrlAdItem> initialSources = new List<UrlAdItem>
            {
                new UrlAdItem(
                    url: "https://www.tokopedia.com/tokosaya/kaos-polos",
                    title: "Kaos Polos Tokopedia",
                    affiliate: new AffiliateMetadata(
                        platform: AffiliatePlatform.Tokopedia,
                        price: "Rp79.000",
                        soldCount: "2RB+",
                        shopName: "Toko Saya")),
                new UrlAdItem(
                    url: "https://www.tokopedia.com/tokosaya",
                    title: "Toko Saya Official"),
                new UrlAdItem(
                    url: "https://www.tiktok.com/@tokosaya",
                    title: "@tokosaya"),
                new UrlAdItem(
                    url: "https://shop-id.tokopedia.com/pdp/kaos-polos/12345",
                    title: "Kaos Polos TikTok Shop"),
                new UrlAdItem(
                    url: "https://vt.tiktok.com/ZSxxxx/",
                    title: "Produk Viral TikTok Affiliate"),
                new UrlAdItem(
                    url: "https://www.tiktok.com/@tokosaya/video/1234567890123456789",
                    title: "Review Produk Video TikTok",
                    affiliate: new AffiliateMetadata(
                        platform: AffiliatePlatform.TikTokProduct,
                        price: "Rp99.000",
                        videoUrl: "https://www.tiktok.com/@tokosaya/video/1234567890123456789"))
            };

            if (AffiliateCsvAsset != null && !string.IsNullOrEmpty(AffiliateCsvAsset.text))
            {
                initialSources = AffiliateCsvParser.Parse(AffiliateCsvAsset.text, AffiliatePlatform.Shopee);
            }

            UrlAdsSdk.Initialize(delegate(UrlAdsConfig.Builder builder)
            {
                builder
                    .AdSources(initialSources)
                    .RotationStrategy(RotationStrategy.Random)
                    .ClickBehavior(ClickBehavior.ExternalBrowser)
                    .DefaultCloseDelaySeconds(3)
                    .LoadTimeoutMillis(10000L)
                    .MaxFallbackAttempts(2)
                    .CooldownSeconds(0)
                    .MaxImpressionsPerSession(10)
                    .AllowHttp(false)
                    .AllowedDomains(AffiliatePlatformInfo.AllDomains)
                    .EnableDebugLogging(Debug.isDebugBuild);
            });

            _interstitial = new UrlInterstitialAd();
        }

        public void RequestAndShowAd()
        {
            if (_interstitial == null)
            {
                _interstitial = new UrlInterstitialAd();
            }

            _interstitial.Load(new PlaygroundListener(_interstitial));
        }

        public void LoadSharedTextPreset(string sharedText)
        {
            UrlAdItem item = UrlAdItem.FromSharedText(sharedText);
            if (item == null)
            {
                Debug.LogWarning("[UrlAdsPlayground] No valid HTTP(S) link found in shared text.");
                return;
            }
            UrlAdsSdk.UpdateSources(new[] { item });
            Debug.Log("[UrlAdsPlayground] Updated source pool from shared text: " + item.Title + " -> " + item.Url);
        }

        private void OnDestroy()
        {
            if (_interstitial != null)
            {
                _interstitial.Destroy();
                _interstitial = null;
            }
        }

        private sealed class PlaygroundListener : SimpleUrlInterstitialListener
        {
            private readonly UrlInterstitialAd _ad;

            public PlaygroundListener(UrlInterstitialAd ad)
            {
                _ad = ad;
            }

            public override void OnAdLoaded(UrlAdItem adItem)
            {
                Debug.Log("[UrlAdsPlayground] Ad loaded: " + adItem.Id + " (" + adItem.Url + ")");
                if (_ad.IsReady)
                {
                    _ad.Show(this);
                }
            }

            public override void OnAdFailedToLoad(UrlAdError error)
            {
                Debug.LogWarning("[UrlAdsPlayground] Failed to load: " + error);
            }

            public override void OnAdShowed(UrlAdItem adItem)
            {
                Debug.Log("[UrlAdsPlayground] Ad showed: " + adItem.Id);
            }

            public override void OnAdClicked(UrlAdItem adItem, string targetUrl)
            {
                Debug.Log("[UrlAdsPlayground] Ad clicked: " + targetUrl);
            }

            public override void OnAdDismissed(UrlAdItem adItem)
            {
                Debug.Log("[UrlAdsPlayground] Ad dismissed: " + adItem.Id);
            }

            public override void OnAdError(UrlAdItem adItem, UrlAdError error)
            {
                Debug.LogWarning("[UrlAdsPlayground] Ad error: " + error);
            }
        }
    }
}
#endif
