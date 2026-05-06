using UnityEngine;

[RequireComponent(typeof(RecenterPoseListener))]
public class PoseResetHider : MonoBehaviour {

    public static bool HasClosedMenuOnce = false;
    private RecenterPoseListener recenterPoseListener;

    void Awake() {
        recenterPoseListener = GetComponent<RecenterPoseListener>();
        if (HasClosedMenuOnce) {
            Close();
        }
    }

    void OnEnable() {
        recenterPoseListener.OnPoseRecentered.AddListener(OnRecenterPose);
    }

    void OnDisable() {
        recenterPoseListener.OnPoseRecentered.RemoveListener(OnRecenterPose);
    }

    private void OnRecenterPose() {
        Close();
    }

    public void Close() {
        HasClosedMenuOnce = true;
        gameObject.SetActive(false);
    }
}