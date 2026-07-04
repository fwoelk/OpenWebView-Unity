# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-06-22

### Added

- **Tier A** Vulkan-safe live Android WebView via periodic `Bitmap` capture
  (`WebView.draw(Canvas)` → pixel bytes → `Texture2D`). No GPU/Surface/GL
  interop, so it works under Vulkan + IL2CPP/ARM64.
- `OpenWebView` MonoBehaviour C# API: `LoadUrl`, `SetResolution`,
  `PointerDown/Move/Up`, `Scroll`, `Back/Forward/Reload`, `ExecuteJavaScript`,
  plus `GetSelectedText` / `GetWordAt` text-extraction helpers.
- `WebViewPanel` world-space driver: quad + `MeshCollider`, ray → hit UV →
  pointer/scroll mapping, double-sided unlit material.
- Android library (`openwebview.androidlib`) hosting the WebView inside a
  `Presentation` on a `VirtualDisplay`; touch dispatch via `MotionEvent`;
  `evaluateJavascript` results and page-load / JS messages routed back to Unity
  via `UnityPlayer.UnitySendMessage` (called by reflection, no Unity jar needed
  to compile the library).
- `Demo` sample: standalone world-space browser scene (mouse in Editor, XR
  controller ray on device).
