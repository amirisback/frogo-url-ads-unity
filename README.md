<div align="center">

# Frogo URL Ads for Unity

**Zero-tracking, security-hardened URL-based Interstitial Ads SDK for Unity (`com.frogobox.urlads`) — supporting hardened Web Pages, Direct Images, 15 Native Affiliate Card variants (via Android AAR bridge), TikTok's official Embed Player, and a pure-Unity uGUI fallback.**

[![GitHub Pages Docs](https://img.shields.io/badge/Docs-GitHub%20Pages-1D4ED8?style=flat-square&logo=githubpages&logoColor=white)](https://amirisback.github.io/frogo-url-ads-unity/)
[![Pages Deploy](https://github.com/amirisback/frogo-url-ads-unity/actions/workflows/pages.yml/badge.svg)](https://github.com/amirisback/frogo-url-ads-unity/actions/workflows/pages.yml)
[![Version](https://img.shields.io/badge/Version-v1.0.0-0F172A?style=flat-square)](CHANGELOG.md)
[![Unity](https://img.shields.io/badge/Unity-2021.3%2B-000000?style=flat-square&logo=unity&logoColor=white)](package.json)
[![Zero Tracking](https://img.shields.io/badge/Privacy-Zero%20Tracking-15803D?style=flat-square)](https://amirisback.github.io/frogo-url-ads-unity/#data-safety)
[![License](https://img.shields.io/badge/License-Apache%202.0-orange?style=flat-square)](LICENSE)

[**Documentation & Interactive API Reference**](https://amirisback.github.io/frogo-url-ads-unity/) · [**Live Running Examples**](#live-running-examples) · [**Installation**](#installation) · [**Quick Start**](#quick-start) · [**Best Practices**](#production-best-practices-do--dont) · [**Data Safety**](#google-play-console-data-safety-declaration-template)

</div>

---

> **Full Interactive Documentation Portal:** Browse the searchable API reference, interactive C# tabs, 15 native card variant matrix, and full-screen screenshot lightbox at **[https://amirisback.github.io/frogo-url-ads-unity/](https://amirisback.github.io/frogo-url-ads-unity/)**.

Ported from [frogo-url-ads-android](https://github.com/amirisback/frogo-url-ads-android) (`v1.0.0`, commit `101f4d8`).

## Live Running Examples

Native interstitial captures (`1080×2400`) rendered on Android when `AndroidUrlAdsBridge` invokes the bundled `frogo-url-ads-android:1.0.0` AAR. On Unity Editor, Standalone, iOS, WebGL, or Android without the AAR, the SDK automatically falls back to `UrlInterstitialOverlayView` (pure-Unity uGUI).

<table>
  <tr>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/02_interstitial_web_page.png" width="210" alt="Web Page Interstitial" /><br />
      <sub><b>1. Web Page Interstitial</b><br />Hardened WebView + 0–5s ring</sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/03_interstitial_direct_image.png" width="210" alt="Direct Image Creative" /><br />
      <sub><b>2. Direct Image Stage</b><br />Dark #0B0D12 backdrop</sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/04_interstitial_shopee_affiliate.png" width="210" alt="Shopee Affiliate Card" /><br />
      <sub><b>3. Shopee Affiliate</b><br />5 native &amp; playable variants + CSV</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/05_interstitial_play_store.png" width="210" alt="Google Play Store Promo Card" /><br />
      <sub><b>4. Google Play Store Promo</b><br />5 app-promo variants + OG prefetch</sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/06_interstitial_social_creator.png" width="210" alt="Social and Creator Promo Card" /><br />
      <sub><b>5. Social &amp; Creator Card</b><br />YouTube, TikTok, IG, X, Lynk.id</sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/08_interstitial_tokopedia_product.png" width="210" alt="Tokopedia Product Card" /><br />
      <sub><b>6. Tokopedia Product</b><br /><code>AffiliatePlatform.Tokopedia</code></sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/09_interstitial_tokopedia_store.png" width="210" alt="Tokopedia Store Card" /><br />
      <sub><b>7. Tokopedia Store</b><br /><code>AffiliatePlatform.TokopediaStore</code></sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/10_interstitial_tiktok_profile.png" width="210" alt="TikTok Profile Playable Quiz Poll Card" /><br />
      <sub><b>8. TikTok Profile (Quiz Poll)</b><br /><code>AffiliatePlatform.TikTokAccount</code></sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/11_interstitial_tiktok_product.png" width="210" alt="TikTok Shop Product Card" /><br />
      <sub><b>9. TikTok Shop Product</b><br /><code>AffiliatePlatform.TikTokProduct</code></sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/12_interstitial_tiktok_affiliate.png" width="210" alt="TikTok Affiliate Playable Gift Picker Card" /><br />
      <sub><b>10. TikTok Affiliate (Gift Picker)</b><br /><code>AffiliatePlatform.TikTok</code> playable</sub>
    </td>
    <td align="center" width="33%">
      <img src="docs/assets/screenshots/13_interstitial_tiktok_video.png" width="210" alt="TikTok Official Embed Player Interstitial" /><br />
      <sub><b>11. TikTok Video Embed Player</b><br />Muted official player + Shop CTA</sub>
    </td>
    <td align="center" width="33%">
      <a href="https://amirisback.github.io/frogo-url-ads-unity/#showcase"><b>Open Interactive Showcase →</b></a><br /><br />
      <sub>Filter by platform, zoom full-size in lightbox &amp; copy matching Unity C# snippets</sub>
    </td>
  </tr>
</table>

---

## Key Features (v1.0.0)

- **Zero Ad-Server & Zero Tracking:** No advertising IDs, cookies, fingerprinting, or telemetry SDKs. Supply URLs from static lists, CSV exports, Remote Config, or your own API and swap them atomically at runtime (`UrlAdsSdk.UpdateSources` / `UpdateUrls`).
- **Dual-Mode Runtime Architecture:**
  - **Native Android Bridge (`Runtime/Bridge/AndroidUrlAdsBridge.cs`):** Invokes `com.frogobox.urlads.api.UrlAdsSdk` and `UrlInterstitialAd` directly over JNI for full native parity — hardened `WebView`, Safe Browsing, zero `@JavascriptInterface`, strict SSL cancel, 15 playable/editorial cards, official TikTok Embed Player, and `filterTouchesWhenObscured = true`.
  - **Pure-Unity uGUI Fallback (`Runtime/Bridge/UnityFallbackInterstitialBridge.cs` + `Runtime/UI/`):** Renders a platform-styled full-screen overlay (`Ad` badge, 0–5s countdown close control, `#0B0D12` backdrop, bounded `SafeImageLoader` up to 2 MB, CTA button, and error screen) on Editor, Standalone, iOS, WebGL, or Android without the AAR.
- **Engine-Free Pure C# Core:** `Runtime/Model`, `Runtime/Security`, `Runtime/Engine`, and `Runtime/Api` have zero `UnityEngine` dependency so core logic runs cleanly in both Unity EditMode tests and standalone .NET.
- **15 Native Card Variants across 3 Families (`AffiliateVariantRandomizer`):**
  - **`ShopeeCardVariant` (5):** `FullbleedScrim`, `FloatingGlassCard`, `SplitDockCompact`, `PlayableScratchReveal`, `PlayableGiftPicker`
  - **`PlayStoreCardVariant` (5):** `AmbientCenterIcon`, `PlayStoreListing`, `EmeraldAccentCard`, `PlayableTapRhythm`, `PlayableTrySlider`
  - **`SocialCardVariant` (5):** `SpotlightCreatorHero`, `FloatingCreatorCard`, `CreatorShowcaseSheet`, `PlayableLikeBurst`, `PlayableQuizPoll`
- **12 Supported Platforms (`AffiliatePlatform`):** `Shopee`, `TikTok`, `PlayStore`, `YouTube`, `TikTokAccount`, `Instagram`, `X`, `LynkId`, `Tokopedia`, `TokopediaStore`, `TikTokProduct`, and `Other` (+ `AffiliatePlatformInfo.AllDomains`), with automatic `@handle`, YouTube video ID, and TikTok video ID extraction.
- **RFC-4180 CSV Import (`AffiliateCsvParser`):** Zero-dependency parser for Shopee & TikTok Affiliate exports (`string` and `Stream` overloads) with UTF-8 BOM support and automatic stripping of `Komisi` / `Komisi hingga` / `Commission` columns.
- **Security-Hardened Pipeline (`UrlSanitizer`):** HTTPS-only default (`AllowHttp = false`), max 2048-char length, control-char/userinfo/unsafe-scheme/download blocking, strict dot-boundary domain matching, manual redirect validation (up to 5 hops), and redacted debug logging.
- **Delivery Controls & Better Ads Compliance:** `Sequential`, `Random` (non-repeating), and `Weighted` rotation; DNS check + HTTP `HEAD`/`GET Range` preflight probing; `MaxFallbackAttempts` (`0..5`); close delay clamped to `0..5s`; monotonic cooldown & session impression cap; concurrent `Load()` joining.
- **OpenGraph Metadata Fetcher:** Bounded `<head>` slice fetching (up to 2 MB; +96 KB for Play Store screenshots, max 6) while strictly skipping YouTube, Tokopedia, and TikTok pages.

---

## Installation

Requires **Unity `2021.3.0f1`** or newer.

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
2. EDM4U reads [`Editor/FrogoUrlAdsDependencies.xml`](Editor/FrogoUrlAdsDependencies.xml) and resolves `com.github.amirisback:frogo-url-ads-android:1.0.0`, `androidx.core:core-ktx:1.20.0`, `androidx.activity:activity:1.13.1`, and `androidx.webkit:webkit:1.18.0` via JitPack.
3. If the upstream `1.0.0` release/tag is not yet published on JitPack, drop the compiled `.aar` into `Assets/Plugins/Android/`.
4. When R8/ProGuard minification is enabled, include the keep rules from [`Plugins/Android/proguard-urlads.txt`](Plugins/Android/proguard-urlads.txt).

> Pass `useNativeAndroidBridge: false` to `UrlAdsSdk.Initialize(...)` to force the pure-Unity uGUI fallback even when the Android AAR is installed.

---

## Quick Start

### MonoBehaviour (`Initialize → Load → IsReady → Show → Destroy`)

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
                        weight: 3,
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
                        contentType: AdContentType.Image,
                        weight: 1)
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
    public MyAdListener(UrlInterstitialAd ad) { _ad = ad; }

    public override void OnAdLoaded(UrlAdItem adItem)
    {
        if (_ad.IsReady) _ad.Show(this);
    }

    public override void OnAdClicked(UrlAdItem adItem, string targetUrl)
    {
        Debug.Log($"Clicked: {targetUrl}");
    }

    public override void OnAdDismissed(UrlAdItem adItem) { /* Resume game flow */ }
    public override void OnAdFailedToLoad(UrlAdError error) { /* Non-blocking fallback */ }
    public override void OnAdError(UrlAdItem adItem, UrlAdError error) { /* Resume game flow */ }
}
```

<details>
<summary>Shopee / TikTok Affiliate CSV Import &amp; Dynamic Remote Config</summary>

```csharp
using System.Collections.Generic;
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Model;

// From Unity TextAsset (or Stream overload)
List<UrlAdItem> items = AffiliateCsvParser.Parse(csvTextAsset.text, AffiliatePlatform.Shopee);

UrlAdsSdk.Initialize(builder =>
{
    builder
        .AdSources(items)
        .RotationStrategy(RotationStrategy.Random)
        .AllowedDomains(AffiliatePlatformInfo.AllDomains)
        .CooldownSeconds(60)
        .MaxImpressionsPerSession(5);
});

// Swap active pool atomically at runtime
UrlAdsSdk.UpdateSources(remoteItems);
UrlAdsSdk.UpdateUrls(new[] { "https://promo.example.com/season-pass" });
UrlAdsSdk.ResetSessionFrequencyCap();
```

</details>

<details>
<summary>Tokopedia, TikTok &amp; Shared-Text Links</summary>

```csharp
// Auto-detected native card links
UrlAdsSdk.UpdateUrls(new[]
{
    "https://www.tokopedia.com/tokosaya/kaos-polos",      // Tokopedia
    "https://www.tokopedia.com/tokosaya",                 // TokopediaStore
    "https://www.tiktok.com/@tokosaya",                   // TikTokAccount
    "https://shop-id.tokopedia.com/pdp/kaos-polos/12345", // TikTokProduct
    "https://vt.tiktok.com/ZSxxxx/"                       // TikTok (affiliate)
});

// Parse text copied from a marketplace/social app's Share button
UrlAdItem shared = UrlAdItem.FromSharedText("Kaos Polos Hitam https://vt.tokopedia.com/t/ZSxxxx/.");

// Full tiktok.com/@user/video/{id} URLs play muted in TikTok's official Embed Player on Android
UrlAdItem videoAd = new UrlAdItem(
    url: "https://vt.tokopedia.com/t/ZSxxxx/",
    title: "Kaos Polos Hitam",
    affiliate: new AffiliateMetadata(
        platform: AffiliatePlatform.TikTokProduct,
        imageUrl: "https://cdn.example.com/kaos.jpg",
        videoUrl: "https://www.tiktok.com/@tokosaya/video/1234567890123456789"));
```

</details>

---

## Runtime Modes Comparison

| Capability | Android + AAR (`AndroidUrlAdsBridge`) | Editor / Standalone / iOS / WebGL / No AAR (`UnityFallbackInterstitialBridge`) |
| --- | --- | --- |
| **Hardened WebView + Safe Browsing** | Yes (zero `@JavascriptInterface`, strict SSL cancel, download blocking) | Opens validated CTA via `Application.OpenURL` |
| **15 Native & Playable Card Variants** | Yes (`ShopeeCardVariant`, `PlayStoreCardVariant`, `SocialCardVariant`) | Unified platform-styled uGUI overlay (`UrlInterstitialOverlayView`) |
| **Official TikTok Embed Player** | Yes | Fallback card + external open |
| **Tapjacking Protection** | `filterTouchesWhenObscured = true` | Canvas `sortingOrder = 32000` |
| **Direct Image Display** | HTML5 `#0B0D12` wrapper | Bounded `SafeImageLoader` (max 2 MB, 8s timeout, max 3 redirects) |
| **Core Engine Parity** | Delegated to native AAR via JNI | Pure C# engine |

---

## Configuration Summary (`UrlAdsConfig.Builder`)

| Method | Default | Range / Behavior |
| --- | --- | --- |
| `AdSources(items)` / `Urls(urls)` | Empty | Sanitized on ingestion; invalid schemes or disallowed domains are dropped cleanly |
| `RotationStrategy(strategy)` | `Sequential` | `Sequential`, `Random` (no immediate repeat), or `Weighted` (`Weight >= 1`) |
| `DefaultCloseDelaySeconds(s)` | `3` | Clamped to **`0..5`s** (Better Ads Standards); error states unlock at `0s` |
| `LoadTimeoutMillis(ms)` | `10000L` | Clamped to `3000..30000` ms |
| `MaxFallbackAttempts(n)` | `2` | Clamped to `0..5` (total tries = `1 + n`) |
| `CooldownSeconds(s)` | `0` | Negative values clamped to `0`; tracked with monotonic clock (`IUrlAdsClock`) |
| `MaxImpressionsPerSession(max)` | `null` | Values `<= 0` treated as unlimited |
| `ClickBehavior(behavior)` | `ExternalBrowser` | `ExternalBrowser`, `InAppWebView`, or `CallbackOnly` |
| `AllowHttp(allow)` | `false` | HTTPS-only by default |
| `AllowedDomains(domains)` | Empty (allow all) | Strict dot-boundary match (or pass `AffiliatePlatformInfo.AllDomains`) |
| `BlockedDomains(domains)` | Empty | Always overrides `AllowedDomains` |
| `EnableDebugLogging(enable)` | `false` | Logs query-redacted URLs via `UrlAdsLogger` |

> Full searchable API reference (`UrlAdItem`, `AffiliateMetadata`, 12 `AffiliatePlatform` entries, 10 `UrlAdErrorCode` entries, and SDK methods): **[amirisback.github.io/frogo-url-ads-unity/#api-reference](https://amirisback.github.io/frogo-url-ads-unity/#api-reference)**.

---

## Production Best Practices (DO / DON'T)

| Area | DO | DON'T |
| --- | --- | --- |
| **Lifecycle & Memory** | Initialize once at startup; preload early; check `_ad.IsReady`; call `_ad.Destroy()` in `OnDestroy()`. | Leak callbacks to destroyed `MonoBehaviour`s or call `Show()` while `AlreadyShowing`. |
| **Security Hardening** | Keep `AllowHttp(false)`, pin `AllowedDomains`, gate logs with `Debug.isDebugBuild`, keep `proguard-urlads.txt`. | Ship `AllowHttp(true)` in production or expose private commission columns. |
| **Google Play Ads Policy** | Show only at natural pauses (level complete, menu transition), set `CooldownSeconds(60)+` and `MaxImpressionsPerSession`. | Show on cold launch, hijack Back/Escape exit flows, or target children audiences. |
| **Fallback Resilience** | Provide multiple healthy URLs (`MaxFallbackAttempts(2..3)`) and continue gameplay seamlessly on errors. | Block scene loading waiting on network probes or retry `Load()` in a tight loop. |

> **Google Play Families Policy Notice:** `frogo-url-ads-unity` is **not** a Google Play Families Self-Certified Ad SDK. Do not use it to serve ads to children. Full guide: **[Best Practices & Play Policy](https://amirisback.github.io/frogo-url-ads-unity/#best-practices)**.

---

## Google Play Console Data Safety Declaration Template

| Play Console Question | Core SDK (`com.frogobox.urlads`) | Host Developer Action |
| --- | --- | --- |
| **Data sent to Frogobox** | **None** (zero telemetry endpoints) | None |
| **Data sent to other servers** | Device contacts your ad URLs, media hosts, promoted pages (never YouTube, Tokopedia, or TikTok pages), and TikTok's official player for TikTok videos | Declare data collected by pages you control and third parties your ads load |
| **Advertising ID (`AD_ID`)** | **Not requested / Not accessed** | Declare `"No"` unless another SDK in your Unity project uses `AD_ID` |
| **Android permissions** | Only `android.permission.INTERNET` | No extra runtime permissions required |
| **Cookies in WebView ads** | Third-party cookies disabled on Android AAR; landing pages can still set first-party cookies/storage | Check what your landing pages store |

---

## Module Mapping (`frogo-url-ads-android` → `frogo-url-ads-unity`)

| Android Package (`com.frogobox.urlads`) | Unity Path (`Frogobox.UrlAds`) | Notes |
| --- | --- | --- |
| `model.*` | `Runtime/Model/*.cs` | 12 `AffiliatePlatform`s, `AllDomains`, `FromSharedText`, clamping |
| `internal.security.UrlSanitizer` | `Runtime/Security/UrlSanitizer.cs` | HTTPS-only default, control-char/userinfo/scheme/download blocking, dot-boundary match |
| `internal.engine.*` | `Runtime/Engine/*.cs` | Rotation, frequency cap, DNS resolver, HTTP preflight, OpenGraph, fallback, countdown, variants |
| `internal.lifecycle.*` | `Runtime/Internal/*.cs` | `MainThreadDispatcher`, `InterstitialSessionRegistry`, `UrlAdsRuntime` |
| `internal.ui.ImageHtmlWrapper` / `TikTokEmbedPlayer` | `Runtime/Internal/*.cs` | HTML image stage wrapper & official TikTok Embed Player HTML builders |
| `api.*` | `Runtime/Api/*.cs` | `UrlAdsSdk`, `UrlInterstitialAd`, `AffiliateCsvParser`, callbacks, `SimpleUrlInterstitialListener` |
| `internal.ui.UrlInterstitialActivity` / `AffiliateCardView` | `Runtime/Bridge/` + `Runtime/UI/` | `AndroidUrlAdsBridge` (JNI proxy) + `UnityFallbackInterstitialBridge` & uGUI `UrlInterstitialOverlayView` |

---

## Sample & Tests

- **Sample (`Samples~/Playground`):** Import via **Package Manager → Frogo URL Ads → Samples → URL Ads Playground** — includes [`UrlAdsPlaygroundSample.cs`](Samples~/Playground/UrlAdsPlaygroundSample.cs) and [`shopee_affiliate_sample.csv`](Samples~/Playground/shopee_affiliate_sample.csv).
- **EditMode Unit Tests:** [`Tests/Runtime/CorePortTests.cs`](Tests/Runtime/CorePortTests.cs) — run via **Window → General → Test Runner → EditMode → Run All**.

---

## Links & License

- **Documentation Portal:** [https://amirisback.github.io/frogo-url-ads-unity/](https://amirisback.github.io/frogo-url-ads-unity/)
- **Upstream Android SDK:** [amirisback/frogo-url-ads-android](https://github.com/amirisback/frogo-url-ads-android)
- **Changelog:** [CHANGELOG.md](CHANGELOG.md)
- **Code of Conduct:** [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)
- **License:** [Apache License 2.0](LICENSE)
