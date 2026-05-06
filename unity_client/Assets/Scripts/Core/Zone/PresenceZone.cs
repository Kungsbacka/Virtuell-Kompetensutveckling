using UnityEngine;

public class PresenceZone : MonoBehaviour {
    public string ZoneName;
    public float ExtraDistanceTolerance = 0;

    public virtual float GetDistanceToCamera() {
        return Vector3.Distance(transform.position, CameraProvider.Camera.transform.position);
    }

    public virtual float GetAngleToCamera() {
        var targetPosition = transform.position;
        var camera = CameraProvider.Camera;
        Vector3 forward = camera.transform.forward;
        Vector3 cameraToAgent = (targetPosition - camera.transform.position).normalized;
        float angle = Vector3.Angle(forward, cameraToAgent);
        return angle;
    }
}
