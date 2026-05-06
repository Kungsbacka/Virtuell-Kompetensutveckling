using UnityEngine;

public class MicrophoneIconHandler : MonoBehaviour {

    [SerializeField] private GameObject recordingIcon;
    [SerializeField] private GameObject microphoneUnavailableIcon;
    [SerializeField] private GameObject pendingRequestIcon;
    private VoiceSessionManager voiceSessionManager;

    protected virtual void Awake() {
        voiceSessionManager = ServiceLocator.GetOrFind<VoiceSessionManager>();
    }

    void OnEnable() {
        voiceSessionManager.OnSessionStateChanged += OnSessionStateChanged;
    }

    void OnDisable() {
        voiceSessionManager.OnSessionStateChanged -= OnSessionStateChanged;
    }

    private void OnSessionStateChanged(VoiceSessionData session) {
        if (session == null) {
            return;
        }
        recordingIcon.SetActive(session.IsRecording);
        pendingRequestIcon.SetActive(session.IsPending);
    }
}
