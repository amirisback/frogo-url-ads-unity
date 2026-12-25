# Changelog

## 1.0.0 - 2026-12-24

- Initial Unity UPM rewrite (`com.frogobox.urlads`) ported from `frogo-url-ads-android` (`101f4d8`).
- Added pure C# `Model`, `Security`, `Engine`, `Internal`, and `Api` modules with zero `UnityEngine` dependency.
- Added `AndroidUrlAdsBridge` (JNI proxy to `com.frogobox.urlads`) and `UnityFallbackInterstitialBridge` + uGUI `UrlInterstitialOverlayView`.
- Added `Editor/FrogoUrlAdsDependencies.xml`, `Plugins/Android/proguard-urlads.txt`, `Samples~/Playground`, and `Tests/Runtime/CorePortTests.cs`.
