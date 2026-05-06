using UnityEngine;

public class VuMeter : MonoBehaviour {

    private AppMicrophone mic;
    [SerializeField] private RectTransform bar;                         // Själva stapeln
    [SerializeField] private RectTransform voiceDetectionThreshold;     // Tröskelvärdet för att triggera ljudet
    [SerializeField] private RectTransform peak;                        // Peak-pinnen
    [SerializeField] private float fallSpeed = 0.5f;                    // Hur snabbt pinnen faller
    [SerializeField] private float fallAcceleration = 0.05f;            // Hur snabbt pinnen faller
    [SerializeField] private float sensitivity = 5f;                    // Tweaka för att få bra utslag
    private float currentFallSpeed = 0f;
    private float peakValue = 0f;

    void Start() {
        mic = ServiceLocator.GetOrFind<AppMicrophone>();

        float voiceDetectionThresholdValue = mic.GetVoiceDetectionThreshold() * sensitivity;
        voiceDetectionThreshold.anchorMin = new Vector2(0, voiceDetectionThresholdValue);
        voiceDetectionThreshold.anchorMax = new Vector2(1, voiceDetectionThresholdValue);
        voiceDetectionThreshold.anchoredPosition = Vector2.zero;
    }
    void Update() {
        float level = mic.MicLevel * sensitivity;
        level = Mathf.Clamp01(level);

        // Skala stapeln
        bar.localScale = new Vector3(1, level, 1);

        // Peak-logik
        if (level > peakValue) {
            peakValue = level;
            currentFallSpeed = 0f;
        } else {
            currentFallSpeed = Mathf.Min(currentFallSpeed + fallAcceleration * Time.deltaTime, fallSpeed);
            peakValue -= currentFallSpeed * Time.deltaTime;
        }

        peakValue = Mathf.Clamp01(peakValue);

        // Placera peak-pinnen
        peak.anchorMin = new Vector2(0, peakValue);
        peak.anchorMax = new Vector2(1, peakValue);
        peak.anchoredPosition = Vector2.zero;
    }
}
