using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class VersionNumberPrinter : MonoBehaviour {
    private TextMeshProUGUI textMeshProUGUI;

    void Start() {
        textMeshProUGUI = GetComponent<TextMeshProUGUI>();

        UpdateVersionText();
    }

    private void UpdateVersionText() {
        string versionText;

        if (Application.isEditor) {
            versionText = "Unity Play Mode";
        } else {
            string versionName = Application.version;

            int versionCode = GetAndroidVersionCode();

            if (versionCode > 0) {
                versionText = $"Version: {versionName} ({versionCode})";
            } else {
                versionText = $"Version: {versionName}";
            }
        }

        textMeshProUGUI.text = versionText;
    }

    private int GetAndroidVersionCode() {
#if UNITY_ANDROID && !UNITY_EDITOR
        try {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) {
                using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) {
                    using (AndroidJavaObject packageManager = currentActivity.Call<AndroidJavaObject>("getPackageManager")) {
                        string packageName = currentActivity.Call<string>("getPackageName");
                        using (AndroidJavaObject packageInfo = packageManager.Call<AndroidJavaObject>("getPackageInfo", packageName, 0)) {
                            return packageInfo.Get<int>("versionCode");
                        }
                    }
                }
            }
        } catch (System.Exception e) {
            Debug.LogWarning($"Kunde inte hämta Android version code: {e.Message}");
            return 0;
        }
#else
        return 0;
#endif
    }
}
