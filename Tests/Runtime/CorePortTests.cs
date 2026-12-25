#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Bridge;
using Frogobox.UrlAds.Engine;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;
using Frogobox.UrlAds.UI;
using NUnit.Framework;

namespace Frogobox.UrlAds.Tests
{
    public sealed class CorePortTests
    {
        [SetUp]
        public void SetUp()
        {
            UrlAdsRuntime.ResetForTesting();
            AffiliateVariantRandomizer.ResetForTesting();
        }

        [TearDown]
        public void TearDown()
        {
            UrlAdsRuntime.ResetForTesting();
            AffiliateVariantRandomizer.ResetForTesting();
        }

        [Test]
        public void UrlSanitizer_EnforcesHttpsSchemesDomainsAndDownloads()
        {
            Assert.IsFalse(UrlSanitizer.Validate(null).IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("   ").IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("http://example.com").IsValid);
            Assert.IsTrue(UrlSanitizer.Validate("http://example.com", allowHttp: true).IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("javascript:alert(1)").IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("file:///etc/passwd").IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("intent://scan/#Intent").IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("//cdn.example.com/a.png").IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("https://user:pass@example.com").IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("https://example.com/\r\nInjected").IsValid);

            Assert.IsTrue(UrlSanitizer.MatchesDomain("ads.example.com", "example.com"));
            Assert.IsTrue(UrlSanitizer.MatchesDomain("example.com", "*.example.com"));
            Assert.IsFalse(UrlSanitizer.MatchesDomain("evil-example.com", "example.com"));
            Assert.IsFalse(UrlSanitizer.MatchesDomain("notexample.com", "example.com"));

            Assert.IsTrue(UrlSanitizer.Validate("https://sub.example.com/a", allowedDomains: new[] { "example.com" }).IsValid);
            Assert.IsFalse(UrlSanitizer.Validate("https://bad.example.com/a", allowedDomains: new[] { "example.com" }, blockedDomains: new[] { "bad.example.com" }).IsValid);

            Assert.IsTrue(UrlSanitizer.IsBlockedDownload("https://example.com/app.apk", null));
            Assert.IsTrue(UrlSanitizer.IsBlockedDownload("https://example.com/file", "application/vnd.android.package-archive"));
            Assert.IsFalse(UrlSanitizer.IsBlockedDownload("https://example.com/promo.webp", "image/webp"));
            Assert.AreEqual("https://example.com/path", UrlSanitizer.RedactForLogging("https://example.com/path?token=secret#frag"));
        }

        [Test]
        public void AffiliatePlatform_DetectsAllPlatformsHandlesAndVideoIds()
        {
            Assert.AreEqual(AffiliatePlatform.Shopee, AffiliatePlatformInfo.Detect("https://s.shopee.co.id/abc"));
            Assert.AreEqual(AffiliatePlatform.Other, AffiliatePlatformInfo.Detect("https://evil-shopee.co.id/abc"));
            Assert.AreEqual(AffiliatePlatform.PlayStore, AffiliatePlatformInfo.Detect("https://play.google.com/store/apps/details?id=com.a"));
            Assert.AreEqual(AffiliatePlatform.YouTube, AffiliatePlatformInfo.Detect("https://youtu.be/dQw4w9WgXcQ"));
            Assert.AreEqual(AffiliatePlatform.Instagram, AffiliatePlatformInfo.Detect("https://instagram.com/frogobox"));
            Assert.AreEqual(AffiliatePlatform.X, AffiliatePlatformInfo.Detect("https://x.com/frogobox"));
            Assert.AreEqual(AffiliatePlatform.LynkId, AffiliatePlatformInfo.Detect("https://lynk.id/frogobox"));
            Assert.AreEqual(AffiliatePlatform.Other, AffiliatePlatformInfo.Detect("https://not-lynk.id/frogobox"));
            Assert.AreEqual(AffiliatePlatform.Tokopedia, AffiliatePlatformInfo.Detect("https://www.tokopedia.com/tokosaya/kaos-polos"));
            Assert.AreEqual(AffiliatePlatform.TokopediaStore, AffiliatePlatformInfo.Detect("https://www.tokopedia.com/tokosaya"));
            Assert.AreEqual(AffiliatePlatform.TokopediaStore, AffiliatePlatformInfo.Detect("https://www.tokopedia.com/tokosaya/etalase"));
            Assert.AreEqual(AffiliatePlatform.Tokopedia, AffiliatePlatformInfo.Detect("https://www.tokopedia.com/promo"));
            Assert.AreEqual(AffiliatePlatform.TikTokAccount, AffiliatePlatformInfo.Detect("https://www.tiktok.com/@tokosaya"));
            Assert.AreEqual(AffiliatePlatform.TikTokProduct, AffiliatePlatformInfo.Detect("https://shop-id.tokopedia.com/pdp/kaos-polos/12345"));
            Assert.AreEqual(AffiliatePlatform.TikTokProduct, AffiliatePlatformInfo.Detect("https://vt.tokopedia.com/t/ZSxxxx/"));
            Assert.AreEqual(AffiliatePlatform.TikTok, AffiliatePlatformInfo.Detect("https://vt.tiktok.com/ZSxxxx/"));

            Assert.AreEqual("@frogobox", AffiliatePlatformInfo.ExtractHandle("https://instagram.com/frogobox"));
            Assert.IsNull(AffiliatePlatformInfo.ExtractHandle("https://instagram.com/reel/abc"));
            Assert.AreEqual("tokosaya", AffiliatePlatformInfo.ExtractHandle("https://www.tokopedia.com/tokosaya/product"));
            Assert.AreEqual("dQw4w9WgXcQ", AffiliatePlatformInfo.ExtractYouTubeVideoId("https://www.youtube.com/watch?v=dQw4w9WgXcQ"));
            Assert.AreEqual("dQw4w9WgXcQ", AffiliatePlatformInfo.ExtractYouTubeVideoId("https://youtu.be/dQw4w9WgXcQ"));
            Assert.IsTrue(AffiliatePlatformInfo.IsYouTubeChannelUrl("https://www.youtube.com/@frogobox"));
            Assert.AreEqual("1234567890123456789", AffiliatePlatformInfo.ExtractTikTokVideoId("https://www.tiktok.com/@tokosaya/video/1234567890123456789"));
            Assert.IsNull(AffiliatePlatformInfo.ExtractTikTokVideoId("https://vt.tiktok.com/ZSxxxx/"));
        }

        [Test]
        public void AffiliateCsvParser_ParsesRfc4180AndStripsCommissionColumns()
        {
            string csv = "\uFEFFID Produk,Nama Produk,Harga,Penjualan,Nama Toko,Komisi hingga,Komisi,Link Produk,Link Komisi Ekstra,Platform\r\n"
                + "50471,\"Hijab \"\"Two Tone\"\", Lembut\",\"21,8RB\",4RB+,Toko A,10%,Rp2.178,https://shopee.co.id/product/1/50471,https://s.shopee.co.id/abc,\r\n"
                + "9001,Kaos TikTok,55RB,100,Toko B,12%,Rp6.600,https://shop-id.tokopedia.com/pdp/kaos/9001,https://vt.tokopedia.com/t/ZS999/,\r\n"
                + "9002,Toko Resmi,,,,, ,https://www.tokopedia.com/tokoresmi,,Toko Tokopedia\r\n"
                + "9003,Missing Url Row,,,,,,,,\r\n";

            List<UrlAdItem> items = AffiliateCsvParser.Parse(csv, AffiliatePlatform.Shopee);
            Assert.AreEqual(3, items.Count);
            Assert.AreEqual("shopee_50471", items[0].Id);
            Assert.AreEqual("Hijab \"Two Tone\", Lembut", items[0].Title);
            Assert.AreEqual(AdContentType.AffiliateCard, items[0].ContentType);
            Assert.AreEqual("https://s.shopee.co.id/abc", items[0].Url);
            Assert.AreEqual("https://shopee.co.id/product/1/50471", items[0].Affiliate.ProductPageUrl);
            Assert.AreEqual(AffiliatePlatform.TikTok, items[1].Affiliate.Platform);
            Assert.AreEqual(AffiliatePlatform.TokopediaStore, items[2].Affiliate.Platform);
        }

        [Test]
        public void UrlAdsConfigAndItem_ClampBoundsAndParseSharedText()
        {
            UrlAdItem item = UrlAdItem.FromSharedText("Kaos Polos Hitam https://vt.tokopedia.com/t/ZSxxxx/.");
            Assert.IsNotNull(item);
            Assert.AreEqual("Kaos Polos Hitam", item.Title);
            Assert.AreEqual("https://vt.tokopedia.com/t/ZSxxxx/", item.Url);
            Assert.IsNull(UrlAdItem.FromSharedText("tanpa tautan sama sekali"));

            UrlAdItem clampedItem = new UrlAdItem("https://example.com", durationSeconds: 99, weight: 0);
            Assert.AreEqual(5, clampedItem.DurationSeconds.Value);
            Assert.AreEqual(1, clampedItem.Weight);

            UrlAdsConfig config = new UrlAdsConfig.Builder()
                .DefaultCloseDelaySeconds(10)
                .LoadTimeoutMillis(500L)
                .MaxFallbackAttempts(9)
                .CooldownSeconds(-5)
                .MaxImpressionsPerSession(0)
                .AllowedDomains(new[] { "*.Example.COM.", "  " })
                .Build();

            Assert.AreEqual(5, config.DefaultCloseDelaySeconds);
            Assert.AreEqual(3000L, config.LoadTimeoutMillis);
            Assert.AreEqual(5, config.MaxFallbackAttempts);
            Assert.AreEqual(0, config.CooldownSeconds);
            Assert.IsNull(config.MaxImpressionsPerSession);
            Assert.IsTrue(config.AllowedDomains.Contains("example.com"));
            Assert.AreEqual(1, config.AllowedDomains.Count);
        }

        [Test]
        public void RotationEngineAndVariantRandomizer_AvoidImmediateRepeats()
        {
            AdRotationEngine engine = new AdRotationEngine(new Random(42));
            List<UrlAdItem> items = new List<UrlAdItem>
            {
                new UrlAdItem("https://a.example.com", id: "a", weight: 1),
                new UrlAdItem("https://b.example.com", id: "b", weight: 5),
                new UrlAdItem("https://c.example.com", id: "c", weight: 1)
            };

            Assert.AreEqual("a", engine.SelectNext(items, RotationStrategy.Sequential).Id);
            Assert.AreEqual("b", engine.SelectNext(items, RotationStrategy.Sequential).Id);
            Assert.AreEqual("c", engine.SelectNext(items, RotationStrategy.Sequential).Id);
            Assert.AreEqual("a", engine.SelectNext(items, RotationStrategy.Sequential).Id);

            string prev = null;
            for (int i = 0; i < 20; i++)
            {
                string next = engine.SelectNext(items, RotationStrategy.Random).Id;
                Assert.AreNotEqual(prev, next);
                prev = next;
            }

            Random rng = new Random(7);
            ShopeeCardVariant lastShopee = AffiliateVariantRandomizer.NextShopeeVariant(rng);
            for (int i = 0; i < 20; i++)
            {
                ShopeeCardVariant next = AffiliateVariantRandomizer.NextShopeeVariant(rng);
                Assert.AreNotEqual(lastShopee, next);
                lastShopee = next;
            }
        }

        [Test]
        public void FrequencyCapCountdownAndSessionRegistry_WorkDeterministically()
        {
            FakeClock clock = new FakeClock(1000L);
            FrequencyCapManager cap = new FrequencyCapManager(clock);
            UrlAdsConfig config = new UrlAdsConfig.Builder()
                .CooldownSeconds(10)
                .MaxImpressionsPerSession(2)
                .Build();

            Assert.IsTrue(cap.CheckEligibility(config).IsAllowed);
            cap.RecordImpression();
            cap.RecordDismissal();
            Assert.IsFalse(cap.CheckEligibility(config).IsAllowed);
            Assert.AreEqual(10000L, cap.GetRemainingCooldownMillis(config));
            clock.Advance(10000L);
            Assert.IsTrue(cap.CheckEligibility(config).IsAllowed);
            cap.RecordImpression();
            Assert.IsFalse(cap.CheckEligibility(config).IsAllowed);

            FakeScheduler scheduler = new FakeScheduler();
            bool unlocked = false;
            long lastRem = -1;
            CountdownController cc = new CountdownController(
                delegate(long rem, long total) { lastRem = rem; },
                delegate { unlocked = true; },
                clock,
                scheduler);
            cc.Start(3);
            Assert.IsTrue(cc.IsLocked);
            clock.Advance(1500L);
            cc.Pause();
            Assert.AreEqual(1500L, cc.RemainingMillisSnapshot);
            clock.Advance(5000L);
            Assert.AreEqual(1500L, cc.RemainingMillisSnapshot);
            cc.Resume();
            clock.Advance(1500L);
            cc.Step();
            Assert.IsTrue(unlocked);
            Assert.AreEqual(0L, cc.RemainingMillisSnapshot);
            Assert.Greater(lastRem, 0L);

            InterstitialSessionRegistry registry = new InterstitialSessionRegistry(clock, 5000L);
            Assert.IsTrue(registry.TryAcquireDisplay());
            Assert.IsTrue(registry.IsShowing);
            InterstitialSession session = registry.Register(
                UrlAdItem.FromUrl("https://example.com"),
                "https://example.com",
                AdContentType.WebPage,
                config,
                null);
            clock.Advance(6000L);
            Assert.AreEqual(1, registry.SweepOrphans());
            Assert.IsFalse(registry.IsShowing);
            Assert.IsNull(registry.Get(session.Token));
        }

        [Test]
        public void OpenGraphFetcherAndTikTokHelpers_RespectProhibitedDomains()
        {
            UrlAdsConfig config = new UrlAdsConfig.Builder()
                .AllowedDomains(AffiliatePlatformInfo.AllDomains)
                .Build();

            Assert.IsTrue(OpenGraphMetadataFetcher.IsFetchProhibited("https://www.youtube.com/watch?v=dQw4w9WgXcQ"));
            Assert.IsTrue(OpenGraphMetadataFetcher.IsFetchProhibited("https://www.tokopedia.com/tokosaya/kaos"));
            Assert.IsTrue(OpenGraphMetadataFetcher.IsFetchProhibited("https://www.tiktok.com/@tokosaya"));
            Assert.IsFalse(OpenGraphMetadataFetcher.IsFetchProhibited("https://play.google.com/store/apps/details?id=com.example"));

            string html = "<html><head>"
                + "<meta property=\"og:title\" content=\"Demo App - Apps on Google Play\" />"
                + "<meta property=\"og:description\" content=\"Cool game\" />"
                + "<meta property=\"og:image\" content=\"https://play-lh.googleusercontent.com/icon=w240\" />"
                + "</head><body>"
                + "<img alt=\"Screenshot image\" srcset=\"https://play-lh.googleusercontent.com/shot1=w400 1x, https://play-lh.googleusercontent.com/shot1=w800 2x\" />"
                + "</body></html>";

            OpenGraphMetadata og = OpenGraphMetadataFetcher.ParseHeadHtml(
                html,
                "https://play.google.com/store/apps/details?id=com.example",
                config);
            Assert.AreEqual("Demo App", og.Title);
            Assert.AreEqual("Cool game", og.Description);
            Assert.AreEqual(1, og.ScreenshotUrls.Count);
            Assert.AreEqual("https://play-lh.googleusercontent.com/shot1=w800", og.ScreenshotUrls[0]);

            string vidId = TikTokEmbedPlayer.ResolveVideoId(
                null,
                "https://www.tiktok.com/@tokosaya/video/1234567890123456789",
                config);
            Assert.AreEqual("1234567890123456789", vidId);
            Assert.IsTrue(TikTokEmbedPlayer.BuildHostHtml(vidId).Contains("https://www.tiktok.com/player/v1/1234567890123456789"));

            string wrapped = ImageHtmlWrapper.BuildHtml("https://cdn.example.com/a.png?x=1&y=2", "https://example.com\" onclick=\"evil()", "A<B>");
            Assert.IsTrue(wrapped.Contains("&amp;y=2"));
            Assert.IsTrue(wrapped.Contains("&quot;"));
            Assert.IsTrue(wrapped.Contains("A&lt;B&gt;"));
            Assert.AreEqual("Rp21,8RB", AffiliateCardStrings.FormatPrice("21,8RB"));
            Assert.AreEqual("Gratis", AffiliateCardStrings.FormatPrice("Gratis"));
        }

        [Test]
        public void FallbackCoordinatorAndAdLifecycle_HandleFallbackAndJoin()
        {
            List<UrlAdItem> pool = new List<UrlAdItem>
            {
                new UrlAdItem("https://dead.example.com", id: "dead"),
                new UrlAdItem("https://alive.example.com", id: "alive")
            };
            UrlAdsConfig config = new UrlAdsConfig.Builder()
                .AdSources(pool)
                .MaxFallbackAttempts(2)
                .AllowedDomains(new[] { "example.com" })
                .Build();

            FallbackLoadCoordinator coordinator = new FallbackLoadCoordinator(
                new AdRotationEngine(),
                new FakeProber(delegate(string url)
                {
                    if (url.Contains("dead")) return ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "HTTP 404");
                    return ProbeResult.Success(url, 200, "image/webp");
                }),
                new FakeHostResolver(true));

            LoadOutcome outcome = coordinator.ExecuteLoad(pool, config);
            Assert.AreEqual(LoadOutcomeKind.Loaded, outcome.Kind);
            Assert.AreEqual("alive", outcome.PreparedAd.AdItem.Id);
            Assert.AreEqual(AdContentType.Image, outcome.PreparedAd.ResolvedContentType);

            UrlAdsRuntime.PreflightProber = new FakeProber(delegate(string url)
            {
                Thread.Sleep(50);
                return ProbeResult.Success(url, 200, "text/html");
            });
            UrlAdsRuntime.HostResolver = new FakeHostResolver(true);
            UrlAdsSdk.Initialize(config, useNativeAndroidBridge: false);

            UrlInterstitialAd ad = new UrlInterstitialAd();
            ManualResetEvent done1 = new ManualResetEvent(false);
            ManualResetEvent done2 = new ManualResetEvent(false);
            UrlAdItem loaded1 = null;
            UrlAdItem loaded2 = null;
            ad.Load(new CallbackBox(delegate(UrlAdItem i) { loaded1 = i; done1.Set(); }));
            ad.Load(new CallbackBox(delegate(UrlAdItem i) { loaded2 = i; done2.Set(); }));
            Assert.IsTrue(done1.WaitOne(3000));
            Assert.IsTrue(done2.WaitOne(3000));
            Assert.IsNotNull(loaded1);
            Assert.IsNotNull(loaded2);
            Assert.AreEqual(loaded1.Id, loaded2.Id);
            Assert.IsTrue(ad.IsReady);
            ad.Destroy();
            Assert.IsFalse(ad.IsReady);
        }

        private sealed class FakeClock : IUrlAdsClock
        {
            private long _now;
            public FakeClock(long start) { _now = start; }
            public long ElapsedRealtimeMillis() { return _now; }
            public void Advance(long ms) { _now += ms; }
        }

        private sealed class FakeScheduler : ICountdownScheduler
        {
            public void PostDelayed(Action action, long delayMillis) { }
            public void RemoveCallbacks(Action action) { }
        }

        private sealed class FakeProber : IUrlPreflightProber
        {
            private readonly Func<string, ProbeResult> _fn;
            public FakeProber(Func<string, ProbeResult> fn) { _fn = fn; }
            public ProbeResult Probe(string url, UrlAdsConfig config) { return _fn(url); }
        }

        private sealed class FakeHostResolver : IHostResolver
        {
            private readonly bool _result;
            public FakeHostResolver(bool result) { _result = result; }
            public bool CanResolve(string host) { return _result; }
        }

        private sealed class CallbackBox : SimpleUrlInterstitialListener
        {
            private readonly Action<UrlAdItem> _onLoaded;
            public CallbackBox(Action<UrlAdItem> onLoaded) { _onLoaded = onLoaded; }
            public override void OnAdLoaded(UrlAdItem adItem) { _onLoaded(adItem); }
        }
    }
}
#endif
