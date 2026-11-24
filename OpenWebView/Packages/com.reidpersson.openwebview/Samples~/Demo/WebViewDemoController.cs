using System.Collections;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

namespace OpenWebViewKit.Demo
{
    /// <summary>
    /// Standalone demo: spawns a <see cref="WebViewPanel"/> in front of the camera, loads a URL,
    /// and drives pointer/scroll input.
    ///
    /// Input is automatic and needs no scene rig wiring:
    /// <list type="bullet">
    /// <item>On an <b>XR device</b> it uses the right-hand controller: aim the ray, pull the trigger
    /// to click/drag links, push the thumbstick up/down to scroll. The camera is head-tracked via a
    /// runtime <see cref="TrackedPoseDriver"/>, so the page floats in world space.</item>
    /// <item>In the <b>Editor / on desktop</b> (no XR device) it falls back to the mouse: cursor over
    /// the panel, hold left button to click/drag, scroll wheel to scroll.</item>
    /// </list>
    /// On-screen IMGUI buttons handle Back/Forward/Reload, URL entry, and reading the text selection.
    ///
    /// Prefer a full XR Interaction Toolkit rig? Drop an "XR Origin (XR Rig)" into the scene instead;
    /// this controller's input is independent of it and they coexist fine.
    /// </summary>
    public class WebViewDemoController : MonoBehaviour
    {
        [SerializeField] GameObject _panelPrefab;
        [SerializeField] string _startUrl = "https://en.wikipedia.org/wiki/Unity_(game_engine)";
        [Tooltip("Load a built-in self-contained page that exercises every feature on ONE page: context " +
                 "menu (long-press), single + multiple <select>, date/color pickers, tel:/mailto:/custom-" +
                 "scheme links, and text selection. It's served via RegisterCustomResource, so it also " +
                 "tests that. Turn off (and set Start Url) for normal browsing.")]
        [SerializeField] bool _loadFeatureTestPage = false;
        [SerializeField] Vector2 _panelWorldSize = new Vector2(1.2f, 1.2f);
        [Tooltip("How far in front of the user (metres) to place the world-space panel.")]
        [SerializeField] float _viewDistance = 1.2f;
        [Tooltip("Delay before placing the panel, so XR head tracking has a valid pose first.")]
        [SerializeField] float _placementDelay = 0.4f;
        [SerializeField] bool _setUpHeadTracking = true;

        [Header("Tier B B1b test (native solid-color texture)")]
        [Tooltip("Create a native Vulkan VkImage, clear it to a color, and show it on a quad via " +
                 "Texture2D.CreateExternalTexture — verifies the native-texture -> Unity path.")]
        [SerializeField] bool _runB1bTextureTest = false;

        [Tooltip("On each load, synthesize one mouseover on a page link and log the hover plumbing " +
                 "(hook installed? JS interface present? event received?) — proves the chain end to end " +
                 "without pointing a controller at the panel.")]
        [SerializeField] bool _hoverSelfTest = true;
        [SerializeField] Color _b1bColor = new Color(1f, 0.45f, 0f, 1f); // orange

        [Header("Multi-panel routing test")]
        [Tooltip("Spawn a second, independent panel loading a different URL — verifies that " +
                 "UnitySendMessage callbacks route per-instance (no cross-fire).")]
        [SerializeField] bool _spawnSecondPanel = false;
        [SerializeField] string _secondUrl = "https://example.com";

        [Header("Leak-test hook (throwaway)")]
        [Tooltip("Left-hand X button destroys and recreates the primary panel. Each destroy runs the " +
                 "native teardown (nativeReleaseImages) — watch logcat for 'ReleaseAllImports: freed N' " +
                 "and confirm GPU memory stays flat across cycles.")]
        [SerializeField] bool _enableRespawnTest = false;

        [Tooltip("Left-hand Y button cycles the panel resolution (SetResolution). In Tier B this " +
                 "rebuilds the AHB capture surface + external texture at the new size.")]
        [SerializeField] bool _enableResizeTest = false;

        [Tooltip("Left stick-click cycles a JS alert/confirm/prompt to test the OnJsDialog event " +
                 "(the demo auto-responds; logcat shows the dialog + the value JS received).")]
        [SerializeField] bool _enableDialogTest = false;

        [Tooltip("Left stick-click runs window.open(...) to test OnNewWindowRequested (the demo opens " +
                 "it in place). Enable only one of the left-stick tests at a time.")]
        [SerializeField] bool _enableNewWindowTest = false;

        WebViewPanel _panel;
        OpenWebView _web;
        Camera _camera;
        Transform _panelTf;
        LineRenderer _pointerLine;
        bool _placed;
        float _spawnTime;
        bool _recenterHeld;
        bool _backHeld;        // left-grip edge debounce (Back)
        bool _fwdHeld;         // right-grip edge debounce (Forward)
        bool _dialogHeld;      // left stick-click edge debounce (dialog test)
        int _dialogIdx;        // which test dialog to fire next
        bool _newWindowHeld;   // left stick-click edge debounce (new-window test)
        Vector2 _lastUv;       // last pointer hit on the panel (bottom-left origin)
        bool _hasHit;
        bool _wordHeld;        // A-button edge debounce
        bool _selectHeld;      // thumbstick-click edge debounce
        bool _respawnHeld;     // left-X edge debounce (leak-test respawn)
        bool _resizeHeld;      // left-Y edge debounce (resize test)
        bool _resizeBig = true; // current resize-test state
        bool _inputFocused;    // an editable field is focused in the page
        float _lastGeoLog;     // throttle for the scroll/geometry diagnostic
#if ENABLE_INPUT_SYSTEM
        InputAction _aimPos;   // OpenXR controller AIM/pointer pose (where you point, not the grip)
        InputAction _aimRot;
#endif
        string _urlField;
        string _statusText = "Loading…";

        void Start()
        {
            _camera = Camera.main;
            _urlField = _startUrl;

            if (_panelPrefab == null)
            {
                Debug.LogError("[OpenWebView Demo] Panel Prefab is not assigned.");
                enabled = false;
                return;
            }

            SpawnPrimaryPanel();

            if (_spawnSecondPanel) SpawnSecondPanel();
            if (_runB1bTextureTest) StartCoroutine(RunB1bTextureTest());

            CreatePointerLine();
            if (_setUpHeadTracking) SetUpHeadTracking();
            SetUpAimPose();
        }

        // Instantiate the primary panel, wire its events, load the start URL, and place it. Factored
        // out of Start so the leak-test hook can tear it down and recreate it.
        void SpawnPrimaryPanel()
        {
            var go = Instantiate(_panelPrefab);
            _panelTf = go.transform;
            _panelTf.localScale = new Vector3(_panelWorldSize.x, _panelWorldSize.y, 1f);

            _panel = go.GetComponent<WebViewPanel>();
            _web = _panel != null ? _panel.WebView : null;

            if (_web != null)
            {
                _web.OnPageStarted += url => Debug.Log("[OpenWebView Demo] OnPageStarted: " + url);
                _web.OnPageLoaded += () =>
                {
                    _statusText = "Loaded";
                    LogPageGeometry();
                    if (_hoverSelfTest) StartCoroutine(HoverSelfTest());
                };
                _web.OnError += err => { _statusText = "Error: " + err; Debug.Log("[OpenWebView Demo] OnError: " + err); };
                _web.OnInputFocusChanged += f => { _inputFocused = f; _statusText = f ? "input focused" : "input blurred"; Debug.Log("[OpenWebView Demo] InputFocus: " + f); };
                // Hover classification: pulse the ray-hand controller so the kind under the ray is
                // perceptible without looking — Link/Control/Editable/Frame, plus a faint tick on None
                // so leaving a control (or the panel) is directly observable.
                _web.OnHoverChanged += (kind, url) =>
                {
                    PulseHoverHaptics(kind);
                    _statusText = "Hover: " + kind;
                    Debug.Log("[OpenWebView Demo] Hover: " + kind + (string.IsNullOrEmpty(url) ? "" : " " + url));
                };
                _web.OnMessage += msg => Debug.Log("[OpenWebView Demo] JS message: " + msg);
                // Tier-1 page metadata
                _web.OnTitleChanged += t => { _statusText = "Title: " + t; Debug.Log("[OpenWebView Demo] Title: " + t); };
                _web.OnProgressChanged += p => Debug.Log("[OpenWebView Demo] Progress: " + Mathf.RoundToInt(p * 100f) + "%");
                _web.OnNavStateChanged += (b, f) => Debug.Log("[OpenWebView Demo] Nav: back=" + b + " fwd=" + f);
                _web.OnFaviconChanged += tex => Debug.Log("[OpenWebView Demo] Favicon: " + (tex != null ? tex.width + "x" + tex.height : "null"));
                _web.OnFullscreenChanged += fs => Debug.Log("[OpenWebView Demo] Fullscreen: " + fs);
                // Tier-2: a real browser would fetch this; the demo just logs the metadata.
                _web.OnDownloadRequested += d => Debug.Log("[OpenWebView Demo] Download: '" + d.Filename +
                    "' (" + d.MimeType + ", " + d.ContentLength + "B) " + d.Url);
                // Tier-2: a real browser shows an in-VR prompt; the demo logs + grants so we can verify
                // the page's getUserMedia/geolocation call proceeds.
                _web.OnPermissionRequested += p =>
                {
                    Debug.Log("[OpenWebView Demo] Permission: " + p.Kinds + " from " + p.Origin + " -> grant");
                    p.Grant();
                };
                // Tier-2: a real browser shows a clear security warning; the demo logs + proceeds so we
                // can verify the proceed path actually loads the page (don't do this in a real browser).
                _web.OnSslError += s =>
                {
                    Debug.Log("[OpenWebView Demo] SslError: " + s.Kind + " " + s.Url + " -> proceed");
                    s.Proceed();
                };
                // Tier-2: a real browser shows a login form; the demo logs + submits the credentials
                // httpbin.org/basic-auth/user/passwd expects, to verify the proceed path returns 200.
                _web.OnHttpAuthRequest += a =>
                {
                    Debug.Log("[OpenWebView Demo] HttpAuth: host=" + a.Host + " realm='" + a.Realm + "' -> proceed");
                    a.Proceed("user", "passwd");
                };
                // Tier-2: a real browser shows an in-VR file picker; the demo writes a tiny test file
                // and hands back its URI so we can verify the round-trip into the page's <input type=file>.
                _web.OnFileChooser += f =>
                {
                    Debug.Log("[OpenWebView Demo] FileChooser: accept=[" + string.Join(",", f.AcceptTypes) +
                              "] multiple=" + f.AllowMultiple + " title='" + f.Title + "'");
                    try
                    {
                        string path = System.IO.Path.Combine(Application.persistentDataPath, "owv_upload_test.txt");
                        System.IO.File.WriteAllText(path, "OpenWebView upload test " + System.DateTime.Now);
                        f.Respond("file://" + path);
                    }
                    catch (System.Exception e) { Debug.LogError("[OpenWebView Demo] file write failed: " + e.Message); f.Cancel(); }
                };
                // Tier-2: log requests blocked by the URL filter (set in the config self-test below).
                _web.OnRequestBlocked += url => Debug.Log("[OpenWebView Demo] RequestBlocked: " + url);
                // Tier-3: scroll position/extent (drives a scrollbar). Logged so scrolling is visible.
                _web.OnScrollChanged += (y, max) => Debug.Log("[OpenWebView Demo] Scroll: " + y + "/" + max);
                // Tier-3: find-in-page match count (drives a "3 / 12" indicator).
                _web.OnFindResult += (active, total) => Debug.Log("[OpenWebView Demo] Find: " + active + "/" + total);
                // Tier-3: text selected — a real browser shows an in-VR copy/search toolbar; the demo
                // logs the text and copies it (the native toolbar is invisible in VR).
                _web.OnTextSelected += text =>
                {
                    Debug.Log("[OpenWebView Demo] TextSelected: '" + text + "' -> copied");
                    _web.CopyToClipboard(text);
                };
                // Tier-3: long-press a link/image -> hit-test context menu. A real browser shows an in-VR
                // menu; the demo logs the target and copies a link URL to the clipboard.
                _web.OnContextMenu += req =>
                {
                    Debug.Log("[OpenWebView Demo] ContextMenu: " + req.Kind + " link='" + req.LinkUrl + "' image='" + req.ImageUrl + "'");
                    if (!string.IsNullOrEmpty(req.LinkUrl)) _web.CopyToClipboard(req.LinkUrl);
                };
                // Non-web scheme (tel:/mailto:/custom app scheme) — the app handles the deep link; demo logs it.
                _web.OnNavigationRequest += url => Debug.Log("[OpenWebView Demo] NavigationRequest: " + url);
                _web.OnNewWindowRequested += url =>
                {
                    // A real browser would open a new tab/panel; the demo just opens it in place so we
                    // can verify the URL was captured (the panel navigates to it).
                    Debug.Log("[OpenWebView Demo] NewWindow: " + url);
                    if (!string.IsNullOrEmpty(url)) _web.LoadUrl(url);
                };
                _web.OnJsDialog += d =>
                {
                    Debug.Log("[OpenWebView Demo] JsDialog " + d.Kind + ": '" + d.Message + "'"
                              + (d.Kind == JsDialogKind.Prompt ? " default='" + d.DefaultValue + "'" : ""));
                    // A real app renders an in-VR dialog and responds from it; the demo auto-accepts so
                    // we can verify the round-trip (the page's JS unblocks and gets the value).
                    if (d.Kind == JsDialogKind.Prompt) d.Accept("OWV reply"); else d.Accept();
                };
                // Load via a coroutine that waits for the native bridge. The panel auto-loads its own
                // _initialUrl inside Start() before the bridge exists, so a synchronous LoadUrl here would
                // no-op and the panel would stay on _initialUrl — which is why Start Url seemed ignored.
                StartCoroutine(LoadPrimaryWhenReady());
            }

            // Place once now (so it isn't sitting at the origin) and again after a short delay,
            // by which point XR head tracking has settled on a real HMD pose.
            PlaceInFront();
            _spawnTime = Time.time;
            _placed = false;
        }

        // Throwaway leak-test hook: tear down the primary panel and recreate it. Destroying the
        // panel runs OpenWebView.OnDestroy -> native destroy() -> nativeReleaseImages(), so spamming
        // this lets us watch logcat for "ReleaseAllImports: freed N" and confirm GPU memory is flat.
        void RespawnPanel()
        {
            if (_panelTf != null) Destroy(_panelTf.gameObject);
            _panel = null; _web = null;
            SpawnPrimaryPanel();
            Debug.Log("[OpenWebView Demo] respawned primary panel (leak-test cycle)");
        }

        // Spawn a second, fully independent panel a metre to the right, loading a different URL.
        // Its events are labelled "[Panel B]"; correct routing means logcat shows Panel B loading
        // _secondUrl while the primary panel loads _startUrl — never crossed.
        void SpawnSecondPanel()
        {
            var go = Instantiate(_panelPrefab);
            go.transform.localScale = new Vector3(_panelWorldSize.x, _panelWorldSize.y, 1f);
            if (_panelTf != null)
                go.transform.SetPositionAndRotation(
                    _panelTf.position + _panelTf.right * (_panelWorldSize.x + 0.1f), _panelTf.rotation);

            var panel = go.GetComponent<WebViewPanel>();
            var web = panel != null ? panel.WebView : null;
            if (web == null) return;
            web.OnPageStarted += url => Debug.Log("[OpenWebView Demo][Panel B] OnPageStarted: " + url);
            web.OnPageLoaded += () => Debug.Log("[OpenWebView Demo][Panel B] OnPageLoaded");
            web.OnError += err => Debug.Log("[OpenWebView Demo][Panel B] OnError: " + err);
            StartCoroutine(LoadWhenReady(web, _secondUrl));
        }

        // The panel auto-loads its own default URL inside its Start() before its native bridge
        // exists, so a LoadUrl() issued right after Instantiate is a no-op. Wait until the bridge
        // is ready, then load the requested URL so the panel ends up on the page we want.
        static IEnumerator LoadWhenReady(OpenWebView web, string url)
        {
            float t = 0f;
            while (web != null && !web.IsReady && t < 5f) { t += Time.deltaTime; yield return null; }
            if (web != null) web.LoadUrl(url);
        }

        // Primary panel: wait for the bridge, then load Start Url — or the built-in feature-test page if
        // the checkbox is on / Start Url is just "test". The test page is served via RegisterCustomResource
        // (so loading it also proves that feature). Loading after IsReady overrides the panel's _initialUrl.
        IEnumerator LoadPrimaryWhenReady()
        {
            float t = 0f;
            while (_web != null && !_web.IsReady && t < 5f) { t += Time.deltaTime; yield return null; }
            if (_web == null) yield break;
            bool wantTestPage = _loadFeatureTestPage
                || string.Equals(_startUrl, "test", System.StringComparison.OrdinalIgnoreCase);
            if (wantTestPage)
            {
                _web.RegisterCustomResource("openwebview.test/features", "text/html", FeatureTestHtml);
                _web.LoadUrl("https://openwebview.test/features");
            }
            else _web.LoadUrl(_startUrl);
        }

        // Tier B B1b: ask the native plugin to create a VkImage and clear it to a color (on a
        // render-thread, queue-access event), then wrap it with Texture2D.CreateExternalTexture and
        // show it on a quad next to the panel. If this displays the color, the native-VkImage ->
        // Unity-texture path works end to end (the foundation for the AHardwareBuffer path).
        IEnumerator RunB1bTextureTest()
        {
            const int size = 512;
            OpenWebViewNativePlugin.SetTestImage(size, size, _b1bColor);
            OpenWebViewNativePlugin.ConfigureRenderEvent(OpenWebViewNativePlugin.RenderEventCreateTestImage);
            OpenWebViewNativePlugin.IssueRenderEvent(OpenWebViewNativePlugin.RenderEventCreateTestImage);

            float t = 0f;
            while (!OpenWebViewNativePlugin.ImageReady() && t < 5f) { t += Time.deltaTime; yield return null; }
            var ptr = OpenWebViewNativePlugin.GetImagePtr();
            if (ptr == System.IntPtr.Zero)
            {
                Debug.LogError("[OpenWebView Demo][B1b] native image not ready after 5s");
                yield break;
            }

            // linear:true matches the native image's R8G8B8A8_UNORM (not _SRGB), so Unity's view
            // format is compatible. ptr is a VkImage* (pointer to the handle), per the Vulkan contract.
            var tex = Texture2D.CreateExternalTexture(size, size, TextureFormat.RGBA32, false, true, ptr);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "B1b_NativeTextureQuad";
            Destroy(quad.GetComponent<Collider>());
            var mat = new Material(Shader.Find("OpenWebView/Unlit"));
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            quad.GetComponent<Renderer>().material = mat;
            quad.transform.localScale = new Vector3(_panelWorldSize.x, _panelWorldSize.y, 1f);
            if (_panelTf != null)
                quad.transform.SetPositionAndRotation(
                    _panelTf.position - _panelTf.right * (_panelWorldSize.x + 0.1f), _panelTf.rotation);
            Debug.Log("[OpenWebView Demo][B1b] native external texture created & shown (ptr=" + ptr + ")");
        }

        // Bind to the OpenXR controller AIM pose so the ray points where the user aims (the grip
        // pose's forward runs along the handle, ~45° off, which feels "jacked up").
        void SetUpAimPose()
        {
#if ENABLE_INPUT_SYSTEM
            _aimPos = new InputAction("AimPos", InputActionType.Value,
                "<XRController>{RightHand}/pointerPosition", expectedControlType: "Vector3");
            _aimRot = new InputAction("AimRot", InputActionType.Value,
                "<XRController>{RightHand}/pointerRotation", expectedControlType: "Quaternion");
            _aimPos.Enable();
            _aimRot.Enable();
#endif
        }

        void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            _aimPos?.Dispose();
            _aimRot?.Dispose();
#endif
        }

        void Update()
        {
            if (_enableRespawnTest || _enableResizeTest || _enableDialogTest || _enableNewWindowTest)
            {
                var lh = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                if (_enableRespawnTest)
                {
                    bool x = lh.isValid
                        && lh.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool xb) && xb;
                    if (x && !_respawnHeld) RespawnPanel();
                    _respawnHeld = x;
                }
                if (_enableResizeTest && _web != null)
                {
                    bool y = lh.isValid
                        && lh.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool yb) && yb;
                    if (y && !_resizeHeld)
                    {
                        _resizeBig = !_resizeBig;
                        int s = _resizeBig ? 1280 : 768;
                        _web.SetResolution(s, s);
                        Debug.Log("[OpenWebView Demo] SetResolution -> " + s + "x" + s);
                    }
                    _resizeHeld = y;
                }
                if (_enableDialogTest && _web != null)
                {
                    // Left stick-click cycles alert -> confirm -> prompt; the JS posts its result back
                    // (via OnMessage), so logcat shows the dialog event AND the value JS received.
                    bool c = lh.isValid
                        && lh.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool cb) && cb;
                    if (c && !_dialogHeld)
                    {
                        string[] tests = {
                            "alert('OWV alert test');OpenWebViewNative.postMessage('alert returned');",
                            "OpenWebViewNative.postMessage('confirm='+confirm('OWV confirm test?'));",
                            "OpenWebViewNative.postMessage('prompt='+prompt('OWV prompt test','default text'));"
                        };
                        _web.ExecuteJavaScript(tests[_dialogIdx % 3]);
                        Debug.Log("[OpenWebView Demo] dialog test #" + (_dialogIdx % 3));
                        _dialogIdx++;
                    }
                    _dialogHeld = c;
                }
                if (_enableNewWindowTest && _web != null)
                {
                    bool c = lh.isValid
                        && lh.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool cb) && cb;
                    if (c && !_newWindowHeld)
                    {
                        _web.ExecuteJavaScript("window.open('https://example.com/','_blank');");
                        Debug.Log("[OpenWebView Demo] window.open test");
                    }
                    _newWindowHeld = c;
                }
            }

            if (_panel == null) return;

            // Re-place once after tracking settles; then allow recentering with the controller.
            if (!_placed && Time.time - _spawnTime >= _placementDelay)
            {
                PlaceInFront();
                _placed = true;
            }
            CheckRecenter();
            CheckNav();

            if (TryXrPointer()) return; // controller path (device)
            MousePointer();             // editor / desktop fallback
        }

        // Park the panel in world space in front of the user at eye height, facing them. The Unity
        // Quad's visible face normal is -Z, so pointing transform.forward (+Z) away from the camera
        // turns that face toward the viewer.
        void PlaceInFront()
        {
            if (_panelTf == null || _camera == null) return;
            Vector3 fwd = _camera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 pos = _camera.transform.position + fwd * _viewDistance;
            pos.y = _camera.transform.position.y;
            _panelTf.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, Vector3.up));
        }

        // Basic VR browser nav (the on-screen GUI buttons aren't usable in the headset): left grip =
        // Back, right grip = Forward. Gated on CanGoBack/CanGoForward, which also exercises the Tier-1
        // OnNavStateChanged events.
        void CheckNav()
        {
            if (_web == null) return;
            var lh = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            bool back = lh.isValid && lh.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool lg) && lg;
            if (back && !_backHeld && _web.CanGoBack) { _web.Back(); Debug.Log("[OpenWebView Demo] Back"); }
            _backHeld = back;

            var rh = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool fwd = rh.isValid && rh.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool rg) && rg;
            if (fwd && !_fwdHeld && _web.CanGoForward) { _web.Forward(); Debug.Log("[OpenWebView Demo] Forward"); }
            _fwdHeld = fwd;
        }

        // Synthesize a mouseover on the first link after a load and report the whole hover chain. The
        // hook listens on document in the capture phase, so an event dispatched on an element reaches
        // it exactly as a real pointer move would — no controller or headset interaction needed.
        IEnumerator HoverSelfTest()
        {
            yield return new WaitForSeconds(0.5f); // let onPageFinished finish injecting the hooks
            if (_web == null) yield break;
            _web.ExecuteJavaScript(
                "var a=document.querySelector('a[href]');" +
                "if(a)a.dispatchEvent(new MouseEvent('mouseover',{bubbles:true}));" +
                "setTimeout(function(){window.__owvHoverClear&&window.__owvHoverClear();},1000);" +
                "JSON.stringify({hook:!!window.__owvHover,clear:typeof window.__owvHoverClear," +
                "iface:typeof OpenWebViewNative.onHoverChanged,link:!!a})",
                v => Debug.Log("[OpenWebView Demo] Hover self-test: " + v));
        }

        // Pointer-hand haptic for the hover kind: distinct enough to tell Link / Control / Editable /
        // Frame apart by feel, and a faint tick on None so leaving a control is perceptible.
        static void PulseHoverHaptics(WebHoverKind kind)
        {
            float amplitude, seconds;
            switch (kind)
            {
                case WebHoverKind.Link: amplitude = 0.55f; seconds = 0.025f; break;          // sharp tick
                case WebHoverKind.Control: amplitude = 0.35f; seconds = 0.040f; break;       // softer tick
                case WebHoverKind.EditableField: amplitude = 0.45f; seconds = 0.080f; break; // brief buzz
                case WebHoverKind.Frame: amplitude = 0.25f; seconds = 0.120f; break;         // long low hum
                default: amplitude = 0.12f; seconds = 0.012f; break;                         // None: faint tick
            }
            var hand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (hand.isValid) hand.SendHapticImpulse(0, amplitude, seconds);
        }

        // Re-center the panel in front of the user when the right controller's secondary (B) button
        // is pressed — the on-screen GUI buttons aren't usable in the headset.
        void CheckRecenter()
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool pressed = device.isValid
                && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool b) && b;
            if (pressed && !_recenterHeld)
            {
                if (_inputFocused) _web.SendBackspace(); // delete a char while editing
                else PlaceInFront();
            }
            _recenterHeld = pressed;
        }

        // ---- XR controller ray (UnityEngine.XR.InputDevices — no extra packages, no rig wiring) ----
        bool TryXrPointer()
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!device.isValid) return false;

            // Prefer the OpenXR aim pose (points where you aim); fall back to the grip pose.
            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            bool gotPose = false;
#if ENABLE_INPUT_SYSTEM
            if (_aimPos != null && _aimPos.activeControl != null)
            {
                pos = _aimPos.ReadValue<Vector3>();
                rot = _aimRot.ReadValue<Quaternion>();
                gotPose = true;
            }
#endif
            if (!gotPose)
            {
                if (!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out pos)) return false;
                if (!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rot)) return false;
            }

            var ray = new Ray(pos, rot * Vector3.forward);
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool trigger);
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis);

            _hasHit = _panel.TryRaycast(ray, out _lastUv); // capture hover point for word lookup

            // Push stick down -> page scrolls down. (axis.y is -1 when the stick is pushed down;
            // WebViewPanel negates again before Scroll(), so +axis.y here yields a positive page
            // delta = scroll down. The earlier -axis.y was inverted, which read as "can't scroll down".)
            Vector2 scroll = Mathf.Abs(axis.y) > 0.15f ? new Vector2(0f, axis.y * 0.5f) : Vector2.zero;

            // Left thumbstick up/down = pinch-zoom in/out, centered on where the right hand points.
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            float zoom = 0f;
            if (left.isValid && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 laxis)
                    && Mathf.Abs(laxis.y) > 0.15f)
                zoom = laxis.y; // up = zoom in, down = zoom out

            // Hold the LEFT trigger + drag the RIGHT trigger = link-agnostic text selection (the JS
            // Selection API, not touch, so it sweeps straight across hyperlinks). Release logs the text
            // via OnTextSelected. (Left trigger is otherwise unused; right B is recenter.)
            bool selectMod = left.isValid
                    && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool ltrig) && ltrig;

            _panel.ProcessRay(ray, trigger, scroll, zoom, selectMod);
            DrawPointerLine(ray);

            if (scroll != Vector2.zero && Time.time - _lastGeoLog > 1f) { LogPageGeometry(); _lastGeoLog = Time.time; }

            // A button → word under the pointer; thumbstick click → current selection.
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool aButton);
            if (aButton && !_wordHeld)
            {
                // A on a focused field types a test string (verifies SendText); otherwise looks up the word.
                if (_inputFocused) _web.SendText("OpenWebView ");
                else GetWordAtPointer();
            }
            _wordHeld = aButton;

            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool stickClick);
            if (stickClick && !_selectHeld)
            {
                if (_inputFocused) _web.SendEnter(); // submit the focused field
                else GetSelection();
            }
            _selectHeld = stickClick;
            return true;
        }

        // ---- Text-extraction seam (the integration point for a consuming reading app) ----
        void GetWordAtPointer()
        {
            if (_web == null || !_hasHit) return;
            // highlight:false — don't auto-select in the page (the whitespace boundary selects a
            // whole clause for spaceless scripts like Japanese, which looks like sentence-selection).
            _web.GetWordAt(_lastUv, w =>
            {
                _statusText = string.IsNullOrEmpty(w) ? "(no word)" : "word: " + w;
                Debug.Log("[OpenWebView Demo] GetWordAt(" + _lastUv.ToString("F2") + ") -> '" + w + "'");
            }, false);
        }

        void GetSelection()
        {
            if (_web == null) return;
            _web.GetSelectedText(t =>
            {
                _statusText = string.IsNullOrEmpty(t) ? "(no selection)" : t;
                Debug.Log("[OpenWebView Demo] GetSelectedText -> '" + t + "'");
            });
        }

        // Diagnostic: log page scroll position / content height / viewport so we can tell whether
        // scrolling reaches real content or just whitespace (and desktop-vs-mobile layout).
        void LogPageGeometry()
        {
            _web?.ExecuteJavaScript(
                "JSON.stringify({sy:Math.round(scrollY),sh:document.documentElement.scrollHeight," +
                "ih:Math.round(innerHeight),iw:Math.round(innerWidth),dpr:devicePixelRatio})",
                s => Debug.Log("[OWV-GEO] " + s));
        }

        void MousePointer()
        {
            if (_camera == null) return;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 screenPos = mouse.position.ReadValue();
            Ray ray = _camera.ScreenPointToRay(screenPos);
            bool pressed = mouse.leftButton.isPressed;
            Vector2 scroll = mouse.scroll.ReadValue() / 120f; // wheel notches -> units
            _hasHit = _panel.TryRaycast(ray, out _lastUv); // capture cursor point for word lookup
            _panel.ProcessRay(ray, pressed, scroll);
            if (_pointerLine != null) _pointerLine.enabled = false;
#endif
        }

        // ---- Head tracking: a runtime TrackedPoseDriver so the HMD drives the camera ----
        void SetUpHeadTracking()
        {
#if ENABLE_INPUT_SYSTEM
            if (_camera == null) return;
            var tpd = _camera.GetComponent<TrackedPoseDriver>();
            if (tpd == null) tpd = _camera.gameObject.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.positionInput = new InputActionProperty(
                new InputAction("HMD Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            tpd.rotationInput = new InputActionProperty(
                new InputAction("HMD Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            tpd.positionInput.action.Enable();
            tpd.rotationInput.action.Enable();
#endif
        }

        // ---- Pointer visualization ----
        void CreatePointerLine()
        {
            var lineGo = new GameObject("WebViewPointerLine");
            lineGo.transform.SetParent(transform, false);
            _pointerLine = lineGo.AddComponent<LineRenderer>();
            _pointerLine.widthMultiplier = 0.005f;
            _pointerLine.positionCount = 2;
            _pointerLine.useWorldSpace = true;
            _pointerLine.material = new Material(Shader.Find("Sprites/Default"));
            _pointerLine.startColor = _pointerLine.endColor = new Color(0.3f, 0.8f, 1f, 0.9f);
            _pointerLine.enabled = false;
        }

        void DrawPointerLine(Ray ray)
        {
            if (_pointerLine == null) return;
            float length = 3f;
            if (Physics.Raycast(ray, out RaycastHit hit, 50f)) length = hit.distance;
            _pointerLine.enabled = true;
            _pointerLine.SetPosition(0, ray.origin);
            _pointerLine.SetPosition(1, ray.origin + ray.direction * length);
        }

        void OnGUI()
        {
            const int pad = 10;
            GUILayout.BeginArea(new Rect(pad, pad, 520, 160), GUI.skin.box);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀ Back", GUILayout.Height(28))) _web?.Back();
            if (GUILayout.Button("Forward ▶", GUILayout.Height(28))) _web?.Forward();
            if (GUILayout.Button("⟳ Reload", GUILayout.Height(28))) _web?.Reload();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _urlField = GUILayout.TextField(_urlField ?? string.Empty, GUILayout.Height(26));
            if (GUILayout.Button("Go", GUILayout.Width(60), GUILayout.Height(26))) _web?.LoadUrl(_urlField);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Word at cursor", GUILayout.Height(26))) GetWordAtPointer();
            if (GUILayout.Button("Selected text", GUILayout.Height(26))) GetSelection();
            GUILayout.EndHorizontal();

            GUILayout.Label("  " + _statusText);

            GUILayout.EndArea();
        }

        // Self-contained page (no network) that exercises every feature on one screen. Served via
        // RegisterCustomResource when _loadFeatureTestPage is on. Single-quoted attributes so it embeds
        // cleanly in a C# verbatim string; the image is a 1x1 PNG shown over a CSS background so it's a
        // visible, long-pressable target.
        const string FeatureTestHtml = @"<!doctype html><html><head>
<meta name='viewport' content='width=device-width,initial-scale=1'>
<title>OpenWebView feature test</title>
<style>body{font:18px/1.6 sans-serif;padding:20px;max-width:880px}
h2{margin:22px 0 6px;border-bottom:1px solid #ddd}a{color:#06c}
img{border:1px solid #999;background:#4a90d9;vertical-align:middle;margin:4px}
select,input{font:16px sans-serif;padding:5px;margin:4px 8px 4px 0}</style></head><body>
<h1>OpenWebView feature test</h1>
<p>Plain text to select or look up a word in: the quick brown fox jumps over the lazy dog.</p>
<h2>1. Context menu &mdash; long-press</h2>
<p><a href='https://example.com/page'>A hyperlink</a> &mdash; long-press &rarr; link menu.</p>
<p><img src='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==' width='150' height='95'> &mdash; long-press the image.</p>
<p><a href='https://example.com/linked'><img src='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==' width='110' height='75'></a> &mdash; image inside a link.</p>
<h2>2. Navigation &mdash; non-web schemes</h2>
<p><a href='tel:+15551234567'>tel:</a> &nbsp; <a href='mailto:hi@example.com'>mailto:</a> &nbsp; <a href='myapp://deep/link?x=1'>myapp:// (custom)</a></p>
<h2>3. Selects</h2>
<p>Single: <select><option>Alpha</option><option>Beta</option><option>Gamma</option></select></p>
<p>Multiple: <select multiple size='4'><option>One</option><option>Two</option><option>Three</option><option>Four</option><option>Five</option></select></p>
<h2>4. Pickers &mdash; freeze test</h2>
<p>Date <input type='date'> &nbsp; Color <input type='color'> &nbsp; Text <input type='text' placeholder='focus me'></p>
</body></html>";
    }
}
