using System;
using UnityEngine;

public class SkipInstructionActivator : MonoBehaviour {
    private bool leftPressed = false;
    private bool rightPressed = false;

    public event Action OnSkipInstruction;

    void Update() {
        bool leftButtonDown = OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch);
        bool leftButtonUp = OVRInput.GetUp(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch);

        bool rightButtonDown = OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch);
        bool rightButtonUp = OVRInput.GetUp(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch);

        if (leftButtonDown) {
            leftPressed = true;
        } else if (leftButtonUp) {
            leftPressed = false;
        }

        if (rightButtonDown) {
            rightPressed = true;
        } else if (rightButtonUp) {
            rightPressed = false;
        }

        if (rightButtonDown || leftButtonDown) {
            if (leftPressed && rightPressed) {
                Broadcast.Send("SkipInstructions");
                OnSkipInstruction?.Invoke();
            }
        }
    }
}
