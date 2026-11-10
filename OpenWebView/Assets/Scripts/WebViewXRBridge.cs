using OpenWebViewKit;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Forwards XR Interaction Toolkit ray interactors to a <see cref="WebViewPanel"/>: the ray that hits
/// the panel clicks with its UI press input and scrolls with its UI scroll input.
/// </summary>
public class WebViewXRBridge : MonoBehaviour
{
    [SerializeField] WebViewPanel _panel;
    [Tooltip("Leave empty to use every NearFarInteractor in the scene.")]
    [SerializeField] NearFarInteractor[] _interactors;

    void Update()
    {
        if (_panel == null) return;
        if (_interactors == null || _interactors.Length == 0)
            _interactors = FindObjectsByType<NearFarInteractor>();
        if (_interactors.Length == 0) return;

        // The first ray that hits the panel drives it; otherwise feed an idle ray so a held press releases.
        NearFarInteractor active = _interactors[0];
        foreach (var interactor in _interactors)
        {
            if (interactor == null) continue;
            var o = ((IXRRayProvider)interactor).GetOrCreateRayOrigin();
            if (o != null && _panel.TryRaycast(new Ray(o.position, o.forward), out _)) { active = interactor; break; }
        }

        if (active == null) return;
        var origin = ((IXRRayProvider)active).GetOrCreateRayOrigin();
        if (origin == null) return;
        _panel.ProcessRay(new Ray(origin.position, origin.forward),
            active.uiPressInput.ReadIsPerformed(),
            active.uiScrollInput.ReadValue());
    }
}
