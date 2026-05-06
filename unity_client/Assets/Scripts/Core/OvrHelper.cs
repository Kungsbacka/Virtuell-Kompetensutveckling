using UnityEngine;

public class OvrHelper : MonoBehaviour {
    [SerializeField] private Oculus.Interaction.Locomotion.CharacterController characterController;
    [SerializeField] private OVRCameraRig ovrCameraRig;
    [SerializeField] private GameObject locomotionController;

    public void MoveCameraToPosition(Transform transform) {
        MoveCameraToPosition(transform.position, transform.rotation);
    }

    public void MoveCameraToPosition(Vector3 position, Quaternion rotation) {
        var characterControllerInitialEnabledState = characterController.enabled;
        characterController.enabled = false;
        ovrCameraRig.transform.SetPositionAndRotation(position, rotation);
        characterController.enabled = characterControllerInitialEnabledState;
    }

    public void SetLocomotorEnabled(bool enabled) {
        locomotionController.gameObject.SetActive(enabled);
    }
}