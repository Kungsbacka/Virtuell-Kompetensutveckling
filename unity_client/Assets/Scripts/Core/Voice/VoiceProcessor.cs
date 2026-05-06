using System;
using UnityEngine;

/// <summary>
/// Processes voice input
/// </summary>
public class VoiceProcessor : MonoBehaviour {

    [Header("API Integration")]
    [SerializeField] private bool allowMultipleRequests = false;

    private VoiceApiClient voiceApiClient;
    private ISystemPromptProvider systemPromptProvider;
    private AppMicrophone microphone;
    private AggressionDetector aggressionDetector;
    private WhisperDetector whisperDetector;
    private int pendingRequests = 0;
    public bool IsRecording => microphone.IsRecording;
    public bool IsIdle => !microphone.IsVoiceDetected && pendingRequests == 0;
    public bool HasPendingRequests => pendingRequests > 0;

    public event Action<string> OnVoiceDetected;
    public event Action<string> OnVoiceDiscarded;
    public event Action<string> OnServerRequest;
    public event Action<ApiIntentData, bool, bool> OnServerRequestCompleted;

    private void OnEnable() {
        microphone = ServiceLocator.GetOrFind<AppMicrophone>();
        voiceApiClient = ServiceLocator.GetOrFind<VoiceApiClient>();
        aggressionDetector = ServiceLocator.GetOrFind<AggressionDetector>();
        whisperDetector = ServiceLocator.GetOrFind<WhisperDetector>();
        systemPromptProvider = ServiceLocator.GetOrFind<ISystemPromptProvider>();

        microphone.OnVoiceStopped += OnVoiceChunk;
        microphone.OnVoiceStarted += InternalOnVoiceDetected;
    }

    private void OnDisable() {
        microphone.OnVoiceStopped -= OnVoiceChunk;
        microphone.OnVoiceStarted -= InternalOnVoiceDetected;
    }

    #region Microphone Events

    private void InternalOnVoiceDetected(string voiceSessionId) {
        OnVoiceDetected?.Invoke(voiceSessionId);
    }

    public async void OnVoiceChunk(MicrophoneRecordingData recordingData) {
        if (recordingData.ShouldDiscard) {
            OnVoiceDiscarded?.Invoke(recordingData.VoiceSessionId);
            return;
        }
        if (allowMultipleRequests || pendingRequests == 0) {
            bool isAggressive = aggressionDetector != null && aggressionDetector.IsAggressive(recordingData.VoiceLevels);
            bool isWhisper = whisperDetector != null && whisperDetector.IsWhisper(recordingData.VoiceLevels);
            pendingRequests++;
            var systemPrompt = systemPromptProvider.GetSystemPrompt();
            OnServerRequest?.Invoke(recordingData.VoiceSessionId);
            var result = await voiceApiClient.SendAudio(recordingData.VoiceSessionId, recordingData.Data, microphone.GetMicSampleRate(), microphone.GetChannels(), systemPrompt);
            pendingRequests--;
            OnServerRequestCompleted?.Invoke(result, isAggressive, isWhisper);
        }
    }

    #endregion

}

