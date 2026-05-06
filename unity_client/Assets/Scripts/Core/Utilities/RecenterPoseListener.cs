using UnityEngine;
using UnityEngine.Events;

public class RecenterPoseListener : MonoBehaviour {

    private int recenterCount = -1;

    public UnityEvent OnPoseRecentered;

    void Update() {
        var currentCount = OVRPlugin.GetLocalTrackingSpaceRecenterCount();
        if (recenterCount == -1) {
            recenterCount = currentCount;
        }

        if (recenterCount != currentCount) {
            recenterCount = currentCount;
            OnRecenteredPose();
        }
    }

    // This is another way to do it in case the first way stops working. This way doesn't work for Quest Link however.
    // void OnEnable() {
    //     OVRManager.display.RecenteredPose += OnRecenteredPose;
    // }

    // This is another way to do it in case the first way stops working. This way doesn't work for Quest Link however.
    // void OnDisable() {
    //     OVRManager.display.RecenteredPose -= OnRecenteredPose;
    // }

    private void OnRecenteredPose() {
        OnPoseRecentered?.Invoke();
    }
}
