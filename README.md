# OpenWebView

A free, self-contained **live Android WebView rendered onto a world-space texture** for Unity XR —
a lightweight open-source alternative to paid solutions like Vuplex, for browsing inside VR.

It renders a real, interactive system WebView onto a quad in your scene: load URLs, click links,
scroll, type, run JavaScript, and read selected text. Capture is **Vulkan-safe** — periodic software
`Bitmap` capture (no GPU/Surface/GL interop), so it works under **Vulkan + IL2CPP / ARM64** on
**Meta Quest 3 / 3S** and other Android XR devices, where GL-interop WebView solutions don't.

- **License:** MIT
- **Unity:** 6000.0 LTS · URP · Vulkan · IL2CPP / ARM64
- **Tested on:** Meta Quest 3 / 3S (Horizon OS / Android), OpenXR

## Features

- Live, interactive WebView on a world-space panel (`WebViewPanel` prefab + driver).
- Pointer/ray input mapping (works with a mouse in the Editor and an XR controller ray on-device).
- JavaScript bridge: `ExecuteJavaScript(js, cb)` and page → app messaging (`OnMessage`).
- Serve local content in-process: `RegisterCustomResource(urlSubstring, mime, content)` (string or bytes).
- Text-extraction helpers: `GetSelectedText`, `GetWordAt`, `OnTextSelected`.
- Pointer hover classification: `OnHoverChanged` reports whether the ray is over a link (with its href),
  a control, an editable field, or an embedded frame — for haptics, reticle shape and link previews.
- Rich navigation + lifecycle events: page start/finish, load errors, URL/title/favicon/progress,
  new-window and download requests, JS dialogs, SSL/HTTP-auth, find-in-page, scroll, zoom.
- Per-instance settings: user agent, text/page zoom, URL block-list, media-autoplay policy.

## Requirements

- Unity **6000.0.x** with **Android Build Support** (IL2CPP), URP, **Vulkan** graphics API.
- An Android XR device (developed/verified on Meta Quest 3 / 3S) with an OpenXR rig.
- The WebView renders the Android system WebView, so a WebView provider must be present on-device
  (standard on Quest / Android).

## Install

**Option A — open the project.** Clone this repo and open the `OpenWebView/` Unity project directly
(it includes the package plus a runnable Demo sample).

**Option B — add to your own project (UPM).** Package Manager → *Add package from git URL*:

```
https://github.com/rwpersson/OpenWebView-Unity.git?path=/OpenWebView/Packages/com.reidpersson.openwebview
```

## Quick start

1. Drop the **`WebViewPanel`** prefab into your scene (a quad + collider + pointer driver), or add the
   `WebViewPanel` component to your own quad.
2. Grab the `OpenWebView` and load a page:

```csharp
using OpenWebViewKit;

OpenWebView web = panel.Web;      // the WebViewPanel exposes its OpenWebView
web.OnPageLoaded += () => Debug.Log("loaded: " + web.Url);
web.LoadUrl("https://en.wikipedia.org");

// Read what the user selected (e.g. to feed a dictionary / lookup tool):
web.OnTextSelected += text => Debug.Log("selected: " + text);

// Serve a self-contained local page (no network):
web.RegisterCustomResource("myapp/home", "text/html", "<h1>Hello from Unity</h1>");
web.LoadUrl("https://myapp/home");
```

Open the **Demo** sample (Package Manager → OpenWebView → Samples → Import) for a full world-space
browser: URL bar, links, scroll, and selected-text readout — runs in the Editor with the mouse and
on-device with an XR controller ray.

## How it works

Tier A capture: an Android `WebView` lives in a `Presentation` on a `VirtualDisplay`, forced to a
**software layer**, and is captured each tick via `WebView.draw(Canvas)` → RGBA bytes → a Unity
`Texture2D` (`LoadRawTextureData`). No GPU `Surface` / GL interop, which is what makes it safe under
Vulkan on Quest. Trade-off: no hardware-accelerated video or WebGL (expected for this approach).

The captured texture carries a mip pyramid and anisotropic filtering (level 4), rebuilt on every
captured frame, so small or steeply-angled panels stay sharp instead of shimmering. That applies to
Tier A only — the Tier B GPU path displays a captured hardware buffer, which has no mip levels. See
[ADR-0004](docs/adr/0004-panel-texture-is-mipmapped.md). Sharpness is texture resolution and eye-buffer
density together: the project renders URP at scale 1.5 (~28 px per degree), so a 1 m panel at 1 m wants
~1500 px and the 1280 default is the undersampled side in the near field.

## Testing

The package's EditMode tests cover the pure logic: hover payload parsing (kind string → `WebHoverKind`,
separator handling, malformed payloads), hover-state change suppression, and the panel texture's mip
chain and anisotropic filtering. They need no headset and
no device — run them headlessly:

```
scripts/run-editmode-tests.sh
```

Set `UNITY_PATH` if your editor isn't in the default Unity Hub location. The script uses the Unity
version pinned in `OpenWebView/ProjectSettings/ProjectVersion.txt`, writes results to `TestResults/`,
and exits non-zero on failure. Behaviour that only exists on-device (the page hook, frame coalescing,
the guaranteed `None` on pointer exit) still needs the Quest checklist.

## License

[MIT](LICENSE) © Reid Persson.
