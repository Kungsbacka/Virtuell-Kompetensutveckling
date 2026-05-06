using UnityEngine;

/// <summary>
/// Manages always-on microphone recording for voice detection
/// Starts recording when the game starts and keeps it running continuously
/// </summary>
public class MicActivator : MonoBehaviour {
    private InternetDetector internetDetector;
    private VoiceSessionManager voiceSessionManager;
    private BeatController beatController;
    private AppMicrophone microphone;

    private bool isRecording = false;

    void Awake() {
        internetDetector = ServiceLocator.GetOrFind<InternetDetector>();
        voiceSessionManager = ServiceLocator.GetOrFind<VoiceSessionManager>();
        microphone = ServiceLocator.GetOrFind<AppMicrophone>();
        beatController = ServiceLocator.GetOrFind<BeatController>();
    }

    void OnDestroy() {
        // Stop recording on destroy
        if (microphone != null && microphone.IsRecording) {
            microphone.StopRecording();
        }
    }

    void Update() {
        // Check if we should be recording
        if (!isRecording) {
            TryStartRecording();
        } else if (isRecording && !ShouldBeRecording()) {
            StopRecording();
        }
    }

    private bool ShouldBeRecording() {
        return beatController.ShouldActivateMic;
    }

    private void TryStartRecording() {
        if (microphone == null || microphone.IsRecording) {
            return;
        }

        if (!ShouldBeRecording()) {
            return;
        }

        if (microphone.StartRecording()) {
            isRecording = true;
            Debug.Log("MicActivator: Started always-on microphone recording");
        }
    }

    private void StopRecording() {
        if (microphone != null && microphone.IsRecording) {
            microphone.StopRecording();
            isRecording = false;
            Debug.Log("MicActivator: Stopped microphone recording");
        }
    }
}