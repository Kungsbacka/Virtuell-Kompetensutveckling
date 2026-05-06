using UnityEngine;

public static class CameraProvider {

    private static Camera camera;
    private static float lastCameraChangeTime = 0f;

    public static Camera Camera {
        get {
            if (camera == null || Time.time - lastCameraChangeTime > 1f) {
                camera = Camera.main;
                lastCameraChangeTime = Time.time;
            }

            return camera;
        }
    }

}