# Frogo URL Ads for Unity (`com.frogobox.urlads`)

Zero-tracking, security-hardened URL-based Interstitial Ads SDK for Unity, rewritten from [frogo-url-ads-android](https://github.com/amirisback/frogo-url-ads-android) (`v1.0.0`, commit `101f4d8`).

## Architecture

- **Pure C# Core (`Runtime/Model`, `Runtime/Security`, `Runtime/Engine`, `Runtime/Api`, `Runtime/Internal`)**: Zero `UnityEngine` dependency so core logic is testable both in Unity Test Runner and standalone .NET.
- **Native Android Bridge (`Runtime/Bridge/AndroidUrlAdsBridge.cs`)**: When running on Android with `frogo-url-ads-android:1.0.0` bundled (via External Dependency Manager for Unity / `Editor/FrogoUrlAdsDependencies.xml` or `.aar` in `Plugins/Android/`), invokes `com.frogobox.urlads.api.UrlAdsSdk` and `UrlInterstitialAd` directly over JNI for full native parity:
  - Hardened `WebView` with Safe Browsing, zero `@JavascriptInterface`, strict SSL cancel, and download blocking
  - 15 native & playable affiliate card variants across Shopee, Tokopedia, TikTok Shop, Play Store, and Social/Creator families
  - Official TikTok Embed Player (`tiktok.com/@user/video/{id}`)
  - `filterTouchesWhenObscured = true` tapjacking protection
- **Cross-Platform Unity Fallback (`Runtime/Bridge/UnityFallbackInterstitialBridge.cs` + `Runtime/UI/`)**: Pure uGUI interstitial overlay (`Ad` badge, 0–5s countdown close control, `#0B0D12` backdrop, bounded `SafeImageLoader` up to 2 MB, platform palettes, CTA button, and error screen) for Unity Editor, Standalone, iOS, WebGL, or Android builds without the native AAR.

## Installation (Unity Package Manager)

Add via **Window → Package Manager → + → Add package from git URL…**:

```text
https://github.com/amirisback/frogo-url-ads-unity.git
```

### Android Native Parity (Optional but Recommended)

- Install [External Dependency Manager for Unity (EDM4U)](https://github.com/googlesamples/unity-jar-resolver). It reads `Editor/FrogoUrlAdsDependencies.xml` and resolves `com.github.amirisback:frogo-url-ads-android:1.0.0` from JitPack.
- Note: Upstream `1.0.0` must have a published GitHub release/tag for JitPack resolution; alternatively drop the compiled `.aar` into `Plugins/Android/`.
- When R8/ProGuard minification is enabled, include `Plugins/Android/proguard-urlads.txt`.

## Quick Start

```csharp
using Frogobox.UrlAds.Api;
using Frogobox.UrlAds.Model;
using UnityEngine;

public class AdManager : MonoBehaviour
{
    private UrlInterstitialAd _interstitial;

    void Start()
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
                .AllowedDomains(AffiliatePlatformInfo.AllDomains);
        });

        _interstitial = new UrlInterstitialAd();
        _interstitial.Load(new MyAdListener(_interstitial));
    }

    void OnDestroy()
    {
        if (_interstitial != null) _interstitial.Destroy();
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

    public override void OnAdDismissed(UrlAdItem adItem) { /* Continue game flow */ }
    public override void OnAdFailedToLoad(UrlAdError error) { /* Non-blocking fallback */ }
}
```

## Module Mapping (`frogo-url-ads-android` → `frogo-url-ads-unity`)

| Android Package (`com.frogobox.urlads`) | Unity Namespace (`Frogobox.UrlAds`) | Notes |
| --- | --- | --- |
| `model.*` | `Runtime/Model/*.cs` | Exact parity: 12 `AffiliatePlatform`s, `AllDomains`, `FromSharedText`, clamping |
| `internal.security.UrlSanitizer` | `Runtime/Security/UrlSanitizer.cs` | HTTPS-only default, control-char/userinfo/scheme/download blocking, dot-boundary matching |
| `internal.engine.*` | `Runtime/Engine/*.cs` | Rotation, frequency cap, DNS host resolver, HTTP preflight prober, OpenGraph fetcher, fallback coordinator, countdown, variant randomizer |
| `internal.lifecycle.*` | `Runtime/Internal/*.cs` | `MainThreadDispatcher`, `InterstitialSessionRegistry`, `UrlAdsRuntime` |
| `internal.ui.ImageHtmlWrapper` / `TikTokEmbedPlayer` | `Runtime/Internal/*.cs` | Exact HTML wrapper and official TikTok Embed Player URL/host HTML builders |
| `api.*` | `Runtime/Api/*.cs` | `UrlAdsSdk`, `UrlInterstitialAd`, `AffiliateCsvParser`, callbacks, `SimpleUrlInterstitialListener` |
| `internal.ui.UrlInterstitialActivity` / `AffiliateCardView` | `Runtime/Bridge/AndroidUrlAdsBridge.cs` + `Runtime/UI/*.cs` | Native Android JNI bridge + pure-Unity uGUI overlay fallback |

## Sample & Tests

- Sample: `Samples~/Playground/UrlAdsPlaygroundSample.cs` + `Samples~/Playground/shopee_affiliate_sample.csv`
- Unity Test Runner (EditMode): `Tests/Runtime/CorePortTests.cs`

## License

Apache License 2.0 — see [LICENSE](LICENSE).
