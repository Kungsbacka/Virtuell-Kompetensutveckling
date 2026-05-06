using UnityEngine;

public class DebugActivator : MonoBehaviour {
    [SerializeField] private GameObject[] targetObjects;
    [SerializeField] private Canvas[] targetCanvases;
    [SerializeField] private bool _enabled = false;

    private bool xPressed = false;
    private bool aPressed = false;

    void Start() {
        SetTargetsEnabled(_enabled);
    }

    void Update() {
        // Check X button (left controller)
        bool xButtonDown = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch);
        bool xButtonUp = OVRInput.GetUp(OVRInput.Button.One, OVRInput.Controller.LTouch);

        // Check A button (right controller) 
        bool aButtonDown = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch);
        bool aButtonUp = OVRInput.GetUp(OVRInput.Button.One, OVRInput.Controller.RTouch);

        if (xButtonDown) {
            xPressed = true;
        } else if (xButtonUp) {
            xPressed = false;
        }

        if (aButtonDown) {
            aPressed = true;
        } else if (aButtonUp) {
            aPressed = false;
        }

        if (aButtonDown || xButtonDown) {
            if (xPressed && aPressed && targetObjects != null) {
                _enabled = !_enabled;
                SetTargetsEnabled(_enabled);
            }
        }
    }

    private void SetTargetsEnabled(bool enabled) {
        foreach (var targetObject in targetObjects) {
            targetObject.SetActive(enabled);
        }
        foreach (var targetCanvas in targetCanvases) {
            targetCanvas.enabled = enabled;
        }
    }
}