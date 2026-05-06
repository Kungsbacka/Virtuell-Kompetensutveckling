using System.Collections;
using UnityEngine;

public class CharacterFocusHandler : MonoBehaviour {
    [SerializeField] private CharacterFocus characterFocus;

    void Awake() {
        if (characterFocus == null) {
            characterFocus = GetComponentInChildren<CharacterFocus>();
        }
    }

    public bool IsLookingAtCamera() {
        return characterFocus.IsLookingAtCamera;
    }

    public void LookAtCamera(float seconds = -1f) {
        SetLookAtCamera(true);
        if (seconds != -1f) {
            StopAllCoroutines();
            StartCoroutine(LookAtCameraDelayed(false, seconds));
        }
    }

    public void StopLookingAtCamera() {
        StopAllCoroutines();
        SetLookAtCamera(false);
    }

    private void SetLookAtCamera(bool lookAtCamera) {
        if (characterFocus != null) {
            if (lookAtCamera) {
                characterFocus.SetFocus(CameraProvider.Camera.gameObject, 0, float.MaxValue, 0.7f);
            } else {
                characterFocus.SetFocus(null, 0, 1f, 1.0f);
            }
        }
    }

    private IEnumerator LookAtCameraDelayed(bool lookAtCamera, float seconds) {
        yield return new WaitForSeconds(seconds);
        SetLookAtCamera(lookAtCamera);
    }

    public void SetFocus(GameObject focusObject, int layer, float duration, float weight) {
        characterFocus.SetFocus(focusObject, layer, duration, weight);
    }
}
