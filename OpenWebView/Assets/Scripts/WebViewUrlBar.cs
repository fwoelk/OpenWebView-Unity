using OpenWebViewKit;
using UnityEngine;

/// <summary>
/// Loads a typed address into an <see cref="OpenWebView"/>. Wire a keyboard display's
/// onTextSubmitted event to <see cref="Submit"/>.
/// </summary>
public class WebViewUrlBar : MonoBehaviour
{
    [SerializeField] OpenWebView _webView;

    public void Submit(string text)
    {
        if (_webView == null || string.IsNullOrWhiteSpace(text)) return;

        string url = text.Trim();
        if (!url.Contains("://")) url = "https://" + url;
        Debug.Log("[WebViewUrlBar] Loading " + url);
        _webView.LoadUrl(url);
    }
}
