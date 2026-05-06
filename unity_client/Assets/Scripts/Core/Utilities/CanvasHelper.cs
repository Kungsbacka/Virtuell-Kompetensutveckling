using UnityEngine;
using UnityEngine.UI;
using Oculus.Interaction;

static class CanvasHelper {

    public static void SetCanvasEnabled(OVROverlayCanvas canvas, bool enabled) {
        canvas.enabled = enabled;
        var rayInteractables = canvas.gameObject.GetComponentsInChildren<RayInteractable>(true);
        foreach(var rayInteractable in rayInteractables) {
            rayInteractable.enabled = enabled;
        }
    }

}