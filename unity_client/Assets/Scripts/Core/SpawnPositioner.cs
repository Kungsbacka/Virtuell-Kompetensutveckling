using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SpawnPositioner : MonoBehaviour {
    private Vector3 startPosition;
    private float startYRotation;

    [SerializeField] private OVRCameraRig ovrCameraRig;
    private Transform centerEyeAnchor;

    void Awake() {
        startPosition = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        startYRotation = transform.eulerAngles.y;
        centerEyeAnchor = ovrCameraRig.centerEyeAnchor;
    }

    private void OnEnable() {
        SceneManager.sceneLoaded += ResetCameraOnSceneLoad;
    }

    private void OnDisable() {
        SceneManager.sceneLoaded -= ResetCameraOnSceneLoad;
    }

    void ResetCameraOnSceneLoad(Scene scene, LoadSceneMode mode) {
        if (ovrCameraRig) {
            centerEyeAnchor = ovrCameraRig.centerEyeAnchor;
            StartCoroutine(ResetCamera(startPosition, startYRotation));
        }
    }

    IEnumerator ResetCamera(Vector3 targetPosition, float targetYRotation) {
        yield return new WaitForEndOfFrame();

        float currentRotY = centerEyeAnchor.eulerAngles.y;
        float difference = targetYRotation - currentRotY;
        ovrCameraRig.transform.Rotate(0, difference, 0);

        Vector3 newPos = new(targetPosition.x - centerEyeAnchor.position.x, 0, targetPosition.z - centerEyeAnchor.position.z);
        ovrCameraRig.transform.position += newPos;
    }
}
