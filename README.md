# Frogo URL Ads for Unity (`com.frogobox.urlads`)

[![Unity](https://img.shields.io/badge/Unity-2021.3%2B-000000?logo=unity&logoColor=white)](https://unity.com/)
[![UPM](https://img.shields.io/badge/UPM-com.frogobox.urlads-2563EB)](package.json)
[![Version](https://img.shields.io/badge/Version-1.0.0-10B981)](CHANGELOG.md)
[![License](https://img.shields.io/badge/License-Apache%202.0-orange)](LICENSE)
[![Docs](https://img.shields.io/badge/Docs-GitHub%20Pages-0F766E)](https://amirisback.github.io/frogo-url-ads-unity/)

Zero-tracking, security-hardened URL-based Interstitial Ads SDK for Unity, ported from [frogo-url-ads-android](https://github.com/amirisback/frogo-url-ads-android) (`v1.0.0`, commit `101f4d8`).

📖 **Full Documentation (GitHub Pages):** [amirisback.github.io/frogo-url-ads-unity](https://amirisback.github.io/frogo-url-ads-unity/)

---

## Features

- **Zero Tracking & Privacy-First** — No advertising IDs, cookies, fingerprinting, or third-party analytics SDKs. Commission columns (`Komisi`, `Komisi hingga`, `Commission`) are ignored by the CSV parser and excluded from `AffiliateMetadata`.
- **Dual-Mode Runtime** — Uses native Android JNI bridge (`AndroidUrlAdsBridge`) when the `frogo-url-ads-android` AAR is present on device, and seamlessly falls back to a pure-Unity uGUI overlay (`UnityFallbackInterstitialBridge`) on Editor, Standalone, iOS, WebGL, or Android builds without the AAR.
- **Security-Hardened URL Pipeline** — HTTPS-only by default (`AllowHttp = false`), strict dot-boundary domain matching, control-character & userinfo rejection, non-authority scheme blocking (`javascript:`, `data:`, `file:`, `intent:`), download/APK blocking, manual redirect validation (up to 5 hops), and redacted debug logging.
- **12 Supported Platforms** — Shopee, TikTok Shop Affiliate, Google Play Store, YouTube, TikTok Account, Instagram, X, Lynk.id, Tokopedia Product, Tokopedia Store, TikTok Shop Product, and generic Partner links (`Other`).
- **15 Native Card Variants (Android Native Bridge)** — 5 Shopee/marketplace variants, 5 Play Store variants, and 5 Social/Creator/Store variants with non-repeating randomization (`AffiliateVariantRandomizer`), plus official **TikTok Embed Player** (`tiktok.com/@user/video/{id}`).
- **RFC-4180 Affiliate CSV Import** — Zero-dependency `AffiliateCsvParser` supporting Shopee Affiliate and TikTok Shop Affiliate exports, UTF-8 BOM, quoted fields, multi-column header aliases, gallery URLs (`|` or `;`), and explicit platform overrides.
- **Shared-Text Parsing** — `UrlAdItem.FromSharedText(...)` extracts clean title + URL from marketplace/social app share snippets.
- **Smart Loading & Rotation** — `Sequential`, `Random` (no immediate repeats), and `Weighted` rotation with automatic DNS check, HTTP `HEAD`/`GET Range` preflight probing, and configurable fallback retries (0–5).
- **Better Ads Compliance & Frequency Capping** — Close delay clamped to `0..5s`, pause/resume-aware countdown, session impression caps, cooldown timer, and concurrent `Load()` joining.
- **OpenGraph Metadata Fetcher** — Bounded `<head>` slice fetching (up to 2 MB; +96 KB for Play Store screenshots, max 6) with strict opt-out for YouTube, Tokopedia, and TikTok pages.

---

## Architecture & Runtime Modes

| Layer | Path | Unity Dependency | Purpose |
| --- | --- | --- | --- |
| Models | `Runtime/Model/` | None (pure C#) | `UrlAdsConfig`, `UrlAdItem`, `AffiliateMetadata`, `AffiliatePlatform`, enums, errors |
| Security | `Runtime/Security/` | None (pure C#) | `UrlSanitizer`, `UrlValidationResult`, `UrlAdsLogger` |
| Engine | `Runtime/Engine/` | None (pure C#) | Rotation, frequency cap, countdown, DNS resolver, HTTP preflight prober, OpenGraph fetcher, fallback coordinator, variant randomizer |
| Internal | `Runtime/Internal/` | Minimal (`MainThreadDispatcher`) | `UrlAdsRuntime`, `InterstitialSessionRegistry`, `ImageHtmlWrapper`, `TikTokEmbedPlayer` |
| Public API | `Runtime/Api/` | None (pure C#) | `UrlAdsSdk`, `UrlInterstitialAd`, `AffiliateCsvParser`, callbacks, `SimpleUrlInterstitialListener` |
| Platform Bridge | `Runtime/Bridge/` | Android JNI / uGUI | `AndroidUrlAdsBridge`, `UnityFallbackInterstitialBridge`, `IPlatformInterstitialBridge` |
| Fallback UI | `Runtime/UI/` | Unity uGUI | `UrlInterstitialOverlayView`, `SafeImageLoader`, `AffiliateCardColors`, `AffiliateCardStrings` |
| Editor / Plugins | `Editor/`, `Plugins/Android/` | EDM4U / ProGuard | `FrogoUrlAdsDependencies.xml`, `proguard-urlads.txt` |

### Native Android vs Pure-Unity Fallback

| Capability | Android + Native AAR (`AndroidUrlAdsBridge`) | Editor / Standalone / iOS / WebGL / No AAR (`UnityFallbackInterstitialBridge`) |
| --- | --- | --- |
| Hardened WebView + Safe Browsing | Yes (zero `@JavascriptInterface`, SSL cancel, download blocking) | Opens CTA URL via `Application.OpenURL` |
| 15 Native & Playable Card Variants | Yes (`ShopeeCardVariant`, `PlayStoreCardVariant`, `SocialCardVariant`) | Unified platform-styled uGUI card overlay |
| Official TikTok Embed Player | Yes | Fallback card + external open |
| Tapjacking Protection (`filterTouchesWhenObscured`) | Yes | N/A |
| Direct Image Display | HTML5 `#0B0D12` wrapper | Bounded `SafeImageLoader` (max 2 MB, 8s timeout, max 3 redirects) |
| Rotation, Caps, CSV, Sanitizer, Countdown | Full parity (delegated to native SDK) | Full parity (pure C# engine) |

> Pass `useNativeAndroidBridge: false` to `UrlAdsSdk.Initialize(...)` to force the pure-Unity fallback even when the Android AAR is installed.

---

## Installation

### Requirements

- **Unity**: `2021.3.0f1` or newer (`package.json`)
- **Assembly Definitions**:
  - `Frogobox.UrlAds.Runtime`
  - `Frogobox.UrlAds.Editor` (Editor only)
  - `Frogobox.UrlAds.Tests` (Editor + `UNITY_INCLUDE_TESTS`)

### Option 1: Unity Package Manager (Git URL)

Open **Window → Package Manager → + → Add package from git URL…** and enter:

```text
https://github.com/amirisback/frogo-url-ads-unity.git
```

### Option 2: `Packages/manifest.json`

```json
{
  "dependencies": {
    "com.frogobox.urlads": "https://github.com/amirisback/frogo-url-ads-unity.git"
  }
}
```

### Optional: Android Native Parity (Recommended for Android Builds)

1. Install [External Dependency Manager for Unity (EDM4U)](https://github.com/googlesamples/unity-jar-resolver).
2. EDM4U reads `Editor/FrogoUrlAdsDependencies.xml` and resolves:
   - `com.github.amirisback:frogo-url-ads-android:1.0.0` (via JitPack)
   - `androidx.core:core-ktx:1.20.0`
   - `androidx.activity:activity:1.13.1`
   - `androidx.webkit:webkit:1.18.0`
3. If the upstream tag/release is not yet published on JitPack, place the compiled `.aar` inside `Assets/Plugins/Android/`.
4. When R8/ProGuard minification is enabled, include the keep rules from [`Plugins/Android/proguard-urlads.txt`](Plugins/Android/proguard-urlads.txt).

---

## Quick Start

```csharp
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Model;
using UnityEngine;

public class AdManager : MonoBehaviour
{
    private UrlInterstitialAd _interstitial;

    private void Start()
    {
        UrlAdsSdk.Initialize(builder =>
        {
            builder
                .AdSources(new[]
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
                        url: "https://cdn.example.com/creative.webp",
                        title: "Partner Deal",
                        ctaText: "Learn More",
                        clickUrl: "https://promo.example.com/deal",
                        contentType: AdContentType.Image)
                })
                .RotationStrategy(RotationStrategy.Weighted)
                .ClickBehavior(ClickBehavior.ExternalBrowser)
                .DefaultCloseDelaySeconds(3)   // Clamped to 0..5s
                .LoadTimeoutMillis(10000L)     // Clamped to 3000..30000ms
                .MaxFallbackAttempts(2)        // Clamped to 0..5
                .CooldownSeconds(60)
                .MaxImpressionsPerSession(5)
                .AllowHttp(false)
                .AllowedDomains(AffiliatePlatformInfo.AllDomains)
                .EnableDebugLogging(Debug.isDebugBuild);
        });

        _interstitial = new UrlInterstitialAd();
        _interstitial.Load(new MyAdListener(_interstitial));
    }

    private void OnDestroy()
    {
        if (_interstitial != null)
        {
            _interstitial.Destroy();
            _interstitial = null;
        }
    }
}

sealed class MyAdListener : SimpleUrlInterstitialListener
{
    private readonly UrlInterstitialAd _ad;

    public MyAdListener(UrlInterstitialAd ad)
    {
        _ad = ad;
    }

    public override void OnAdLoaded(UrlAdItem adItem)
    {
        if (_ad.IsReady) _ad.Show(this);
    }

    public override void OnAdClicked(UrlAdItem adItem, string targetUrl)
    {
        Debug.Log($"Clicked: {targetUrl}");
    }

    public override void OnAdDismissed(UrlAdItem adItem)
    {
        // Resume gameplay
    }

    public override void OnAdFailedToLoad(UrlAdError error)
    {
        Debug.LogWarning($"Load failed: {error}");
    }

    public override void OnAdError(UrlAdItem adItem, UrlAdError error)
    {
        Debug.LogWarning($"Show error: {error}");
    }
}
```

> All callbacks (`IUrlInterstitialLoadCallback`, `IUrlInterstitialShowCallback`, `IUrlInterstitialListener`) are marshaled onto the Unity Main Thread automatically.

---

## Configuration Reference (`UrlAdsConfig.Builder`)

| Method | Type | Default | Constraints / Notes |
| --- | --- | --- | --- |
| `AdSources(items)` | `IEnumerable<UrlAdItem>` | Empty | Structured ad items with optional metadata & overrides |
| `Urls(urls)` | `IEnumerable<string>` | Empty | Shorthand merged with `AdSources` via `UrlAdItem.FromUrl(...)` |
| `RotationStrategy(strategy)` | `RotationStrategy` | `Sequential` | `Sequential`, `Random`, or `Weighted` |
| `DefaultCloseDelaySeconds(s)` | `int` | `3` | Clamped to `0..5` (Better Ads compliance) |
| `LoadTimeoutMillis(ms)` | `long` | `10000L` | Clamped to `3000..30000` |
| `MaxFallbackAttempts(n)` | `int` | `2` | Clamped to `0..5` (total attempts = `1 + n`) |
| `CooldownSeconds(s)` | `int` | `0` | Negative values clamped to `0` |
| `MaxImpressionsPerSession(max)` | `int?` | `null` | Values `<= 0` treated as unlimited (`null`) |
| `AllowHttp(allow)` | `bool` | `false` | HTTPS-only by default |
| `ClickBehavior(behavior)` | `ClickBehavior` | `ExternalBrowser` | `ExternalBrowser`, `InAppWebView`, or `CallbackOnly` |
| `AllowedDomains(domains)` | `IEnumerable<string>` | Empty (allow all) | Case-insensitive; strips leading `*.` and dots; strict dot-boundary match |
| `BlockedDomains(domains)` | `IEnumerable<string>` | Empty | Always takes precedence over `AllowedDomains` |
| `EnableDebugLogging(enable)` | `bool` | `false` | Query strings & fragments redacted before logging |

---

## Common Workflows

### Import Shopee / TikTok Affiliate CSV

```csharp
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Model;
using UnityEngine;

// From a Unity TextAsset (or Stream overload)
List<UrlAdItem> items = AffiliateCsvParser.Parse(csvTextAsset.text, AffiliatePlatform.Shopee);
UrlAdsSdk.UpdateSources(items);
```

- Supports UTF-8 BOM, quoted values with escaped quotes (`""`), and CRLF/LF newlines.
- Recognizes Indonesian & English column aliases (`ID Produk`/`Product ID`, `Nama Produk`/`Title`, `Harga`/`Price`, `Penjualan`/`Sold`, `Nama Toko`/`Shop Name`, `Link Komisi Ekstra`/`Affiliate Link`, `Link Produk`/`URL`, `Image URL`/`Gambar`/`Avatar`, `Gallery URLs`, `Video URL`, `Platform`/`Marketplace`).
- Intentionally ignores `Komisi`, `Komisi hingga`, and `Commission` columns.

### Parse Marketplace / Social Share Text

```csharp
UrlAdItem item = UrlAdItem.FromSharedText("Kaos Polos Hitam https://vt.tokopedia.com/t/ZSxxxx/.");
if (item != null)
{
    UrlAdsSdk.UpdateSources(new[] { item });
}
```

### Runtime Pool Update & Session Inspection

```csharp
UrlAdsSdk.UpdateSources(newItems);          // Atomic replace + re-sanitize
UrlAdsSdk.UpdateUrls(new[] { "https://..." });
UrlAdsSdk.ResetSessionFrequencyCap();       // Reset impression count & cooldown

int activeCount = UrlAdsSdk.GetActiveSourceCount();
int impressions = UrlAdsSdk.GetSessionImpressionCount();
long cooldownMs = UrlAdsSdk.GetRemainingCooldownMillis();
```

---

## Supported Platforms (`AffiliatePlatform`)

| Enum | Display Name | Default CTA | Key Domains |
| --- | --- | --- | --- |
| `Shopee` | Shopee | `Beli di Shopee` | `s.shopee.co.id`, `shopee.co.id`, `shp.ee`, `shopee.com`, `img.susercontent.com` |
| `TikTok` | TikTok Shop | `Beli di TikTok Shop` | `vt.tiktok.com`, `vm.tiktok.com`, `tiktok.com`, `shop.tiktok.com`, `shop-id.tokopedia.com`, `vt.tokopedia.com`, `tokopedia.com` |
| `TikTokProduct` | TikTok Shop | `Lihat di TikTok Shop` | `tiktok.com`, `shop-id.tokopedia.com`, `vt.tokopedia.com`, `ibyteimg.com` |
| `TikTokAccount` | TikTok | `Ikuti di TikTok` | `tiktok.com`, `www.tiktok.com`, `m.tiktok.com`, `tiktokcdn.com` |
| `Tokopedia` | Tokopedia | `Beli di Tokopedia` | `tokopedia.com`, `tokopedia.link`, `images.tokopedia.net` |
| `TokopediaStore` | Toko Tokopedia | `Kunjungi Toko` | `tokopedia.com`, `tokopedia.link`, `images.tokopedia.net` |
| `PlayStore` | Google Play | `Install di Play Store` | `play.google.com`, `play-lh.googleusercontent.com` |
| `YouTube` | YouTube | `Tonton di YouTube` | `youtube.com`, `youtu.be`, `m.youtube.com`, `i.ytimg.com`, `yt3.googleusercontent.com`, `yt3.ggpht.com` |
| `Instagram` | Instagram | `Ikuti di Instagram` | `instagram.com`, `instagr.am`, `cdninstagram.com`, `fbcdn.net` |
| `X` | X | `Ikuti di X` | `x.com`, `twitter.com`, `t.co`, `pbs.twimg.com` |
| `LynkId` | Lynk.id | `Buka di Lynk.id` | `lynk.id`, `cdn.lynk.id`, `assets.lynk.id`, `cdn.lynkid.my.id` |
| `Other` | Partner | `Lihat Produk` | _(none — allows custom domains)_ |

Use `AffiliatePlatformInfo.AllDomains` as a convenience preset for `AllowedDomains(...)`.

---

## Error Codes (`UrlAdErrorCode`)

`NotInitialized`, `EmptyOrInvalidSources`, `NetworkUnavailable`, `LoadTimeout`, `WebRenderError`, `AllFallbacksFailed`, `FrequencyCapped`, `AdNotReady`, `InvalidActivityState`, `AlreadyShowing`.

---

## Module Mapping (`frogo-url-ads-android` → `frogo-url-ads-unity`)

| Android Package (`com.frogobox.urlads`) | Unity Path (`Frogobox.UrlAds`) | Notes |
| --- | --- | --- |
| `model.*` | `Runtime/Model/*.cs` | Exact parity: 12 `AffiliatePlatform`s, `AllDomains`, `FromSharedText`, clamping |
| `internal.security.UrlSanitizer` | `Runtime/Security/UrlSanitizer.cs` | HTTPS-only default, control-char/userinfo/scheme/download blocking, dot-boundary matching |
| `internal.engine.*` | `Runtime/Engine/*.cs` | Rotation, frequency cap, DNS resolver, HTTP preflight prober, OpenGraph fetcher, fallback coordinator, countdown, variant randomizer |
| `internal.lifecycle.*` | `Runtime/Internal/*.cs` | `MainThreadDispatcher`, `InterstitialSessionRegistry`, `UrlAdsRuntime` |
| `internal.ui.ImageHtmlWrapper` / `TikTokEmbedPlayer` | `Runtime/Internal/*.cs` | HTML image stage wrapper & official TikTok Embed Player builders |
| `api.*` | `Runtime/Api/*.cs` | `UrlAdsSdk`, `UrlInterstitialAd`, `AffiliateCsvParser`, callbacks, `SimpleUrlInterstitialListener` |
| `internal.ui.UrlInterstitialActivity` / `AffiliateCardView` | `Runtime/Bridge/AndroidUrlAdsBridge.cs` + `Runtime/UI/*.cs` | Native Android JNI bridge + pure-Unity uGUI overlay fallback |

---

## Sample & Tests

- **Sample**: Import **URL Ads Playground** from Package Manager → Samples (`Samples~/Playground/`):
  - [`UrlAdsPlaygroundSample.cs`](Samples~/Playground/UrlAdsPlaygroundSample.cs)
  - [`shopee_affiliate_sample.csv`](Samples~/Playground/shopee_affiliate_sample.csv)
- **Unit Tests (EditMode)**: [`Tests/Runtime/CorePortTests.cs`](Tests/Runtime/CorePortTests.cs) — covers URL sanitization, platform detection, RFC-4180 CSV parsing, clamping & shared text, rotation & variant randomization, frequency capping, countdown, session registry, OpenGraph parsing, TikTok embed helpers, HTML escaping, fallback coordinator, and concurrent `Load()` joining.

Run tests via **Window → General → Test Runner → EditMode → Run All**.

---

## Documentation & Links

- **GitHub Pages Documentation**: [https://amirisback.github.io/frogo-url-ads-unity/](https://amirisback.github.io/frogo-url-ads-unity/) (source in [`docs/`](docs/))
- **Changelog**: [CHANGELOG.md](CHANGELOG.md)
- **Code of Conduct**: [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)
- **Upstream Android SDK**: [amirisback/frogo-url-ads-android](https://github.com/amirisback/frogo-url-ads-android)

## License

Apache License 2.0 — see [LICENSE](LICENSE).
