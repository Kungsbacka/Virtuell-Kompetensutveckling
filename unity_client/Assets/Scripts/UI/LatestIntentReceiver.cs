using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class LatestIntentReceiver : MonoBehaviour {
    private const string ShowTriggeredIntentPlayerPrefsKey = "UI.ShowTriggeredIntent";

    [SerializeField] private float hideDelaySeconds = 3f;
    private TextMeshProUGUI textMeshProUGUI;
    public bool ShowTriggeredIntent { get; private set; } = true;

    void Awake() {
        textMeshProUGUI = GetComponent<TextMeshProUGUI>();
        ShowTriggeredIntent = GetPersistedShowTriggeredIntent();
        if (!ShowTriggeredIntent) {
            HideText();
        }
    }

    public void OnIntent(string intent, string color) {
        if (!ShowTriggeredIntent) {
            return;
        }

        textMeshProUGUI.text = intent;
        if (string.Equals(color, "green", StringComparison.OrdinalIgnoreCase)) {
            textMeshProUGUI.color = Color.green;
        } else if (string.Equals(color, "red", StringComparison.OrdinalIgnoreCase)) {
            textMeshProUGUI.color = Color.red;
        } else if (string.Equals(color, "black", StringComparison.OrdinalIgnoreCase)) {
            textMeshProUGUI.color = Color.black;
        } else {
            textMeshProUGUI.color = Color.black;
        }

        CancelInvoke(nameof(HideText));
        Invoke(nameof(HideText), hideDelaySeconds);
    }

    private void HideText() {
        textMeshProUGUI.text = string.Empty;
    }

    public void SetShowTriggeredIntent(bool showTriggeredIntent) {
        ShowTriggeredIntent = showTriggeredIntent;
        PlayerPrefs.SetInt(ShowTriggeredIntentPlayerPrefsKey, showTriggeredIntent ? 1 : 0);
        PlayerPrefs.Save();

        if (!showTriggeredIntent) {
            CancelInvoke(nameof(HideText));
            HideText();
        }
    }

    public static bool GetPersistedShowTriggeredIntent() {
        return PlayerPrefs.GetInt(ShowTriggeredIntentPlayerPrefsKey, 1) == 1;
    }

}
