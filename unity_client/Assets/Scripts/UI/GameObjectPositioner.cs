using UnityEngine;

class GameObjectPositioner : MonoBehaviour {

    [SerializeField] private float distance = 1.0f;

    void OnEnable() {
        PositionMenuInFrontOfPlayer();
    }

    private void PositionMenuInFrontOfPlayer() {
        var camera = CameraProvider.Camera;

        // Calculate position in front of player
        Vector3 forward = camera.transform.forward;
        Vector3 position = camera.transform.position + forward * distance;

        gameObject.transform.SetPositionAndRotation(position, camera.transform.rotation);
    }
}