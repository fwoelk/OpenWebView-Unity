using NUnit.Framework;
using UnityEngine;

namespace OpenWebViewKit.Tests
{
    /// <summary>
    /// The panel surface is sampled from a distance and at grazing angles, so it must carry a mip
    /// pyramid (ADR-0004) — see <see cref="OpenWebView.Texture"/> and <see cref="OpenWebView.SetResolution"/>.
    /// </summary>
    public class PanelTextureTests
    {
        readonly Color32 Placeholder = new Color32(32, 32, 36, 255);
        GameObject _go;
        OpenWebView _web;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("OpenWebView_Test");
            _web = _go.AddComponent<OpenWebView>();
            _web.SetResolution(64, 64);
        }

        [TearDown]
        public void TearDown()
        {
            if (_web != null && _web.Texture != null) Object.DestroyImmediate(_web.Texture);
            if (_go != null) Object.DestroyImmediate(_go);
        }

        [Test]
        public void PanelTextureCarriesAHalfSizeMipLevel()
        {
            var tex = (Texture2D)_web.Texture;

            // A texture without a mip chain has no level 1; this call is the observation that it does.
            Color32[] level1 = tex.GetPixels32(1);

            Assert.AreEqual(32 * 32, level1.Length, "mip level 1 should be half the surface width and height");
            Assert.AreEqual(Placeholder, level1[0], "mip level 1 should be built from the placeholder pixels");
        }

        [Test]
        public void PanelTextureIsAnisotropicallySampled()
        {
            Assert.AreEqual(4, _web.Texture.anisoLevel, "aniso level 4 per ADR-0004");
            Assert.AreEqual(FilterMode.Bilinear, _web.Texture.filterMode);
            Assert.AreEqual(TextureWrapMode.Clamp, _web.Texture.wrapMode);
        }
    }
}
