using UnityEngine;
using Unity.VisualScripting;
using System;
using System.Collections.Generic;

/// <summary>
/// Simple microphone interface.
/// This class provides basic microphone functionality and is used by VoiceProcessor
/// for voice analysis. Other components should use VoiceProcessor events
/// </summary>
public class AppMicrophone : MonoBehaviour {
    [Header("Microphone Settings")]
    [SerializeField] private int sampleRate = 16000;
    [Tooltip("If true, the Meta Quest microphone will be preferred over other microphones. Mainly when connected to a PC")]
    [SerializeField] private bool preferMetaQuestMicrophone = false;
    [Header("Voice Detection Settings")]
    [Range(0f, 0.1f)][SerializeField] private float voiceDetectionThreshold = 0.015f;
    [SerializeField] private float silenceTimeLimit = 0.6f;
    [Tooltip("Minimum recording duration (excluding silence). Recordings shorter than this will be discarded.")]
    [SerializeField] private float minRecordingDuration = 0.5f;
    [Tooltip("The size of the blocks to analyze")]
    [SerializeField] private int blockSize = 1024;
    private const int recordingTime = 20;
    private string microphoneName = "";
    private bool isRecording = false;
    private int lastPosition = 0;
    private bool recordingChunk = false;
    private float silenceTime = 0f;
    private float skippedTimeSinceLastChunk = 0f;
    private AudioClip micClip;
    private readonly List<float> chunkBuffer = new();
    private float micLevel = 0f;
    private string currentVoiceSessionId = "";
    private readonly List<float> voiceLevels = new();
    public event Action OnRecordStarted;
    public event Action OnRecordStopped;
    public event Action<string> OnVoiceStarted;
    /// <summary>
    /// Called when voice is stopped.
    /// </summary>
    public event Action<MicrophoneRecordingData> OnVoiceStopped;

    public float HangoverTime => silenceTimeLimit;
    public bool IsRecording => isRecording;
    public bool IsVoiceDetected => recordingChunk;
    public float MicLevel => micLevel;
    public float VoiceDetectionThreshold => voiceDetectionThreshold;

    private void Update() {
        if (isRecording) {
            ProcessMicData();
        }
    }

    private void OnDestroy() {
        StopRecording();
        if (micClip != null) {
            DestroyImmediate(micClip);
        }
    }

    public string GetMicName() {
        if (string.IsNullOrEmpty(microphoneName)) {
            InitializeMicrophone();
        }
        return microphoneName;
    }

    public int GetMicSampleRate() {
        return sampleRate;
    }

    public AudioClip GetMicClip() {
        return micClip;
    }

    public int GetChannels() {
        return micClip.channels > 0 ? micClip.channels : 1;
    }

    public int GetMicPosition() {
        return Microphone.GetPosition(GetMicName());
    }

    public float GetVoiceDetectionThreshold() {
        return voiceDetectionThreshold;
    }

    private void InitializeMicrophone() {
        string[] devices = Microphone.devices;
        if (devices.Length > 0) {
            microphoneName = devices[0];
            if (preferMetaQuestMicrophone) {
                foreach (string device in devices) {
                    // If meta quest microphone is detected, use it
                    if (device.ContainsInsensitive("ANDROID") || device.ContainsInsensitive("OCULUS")) {
                        microphoneName = device;
                        break;
                    }
                }
            }
        }
    }

    public bool StartRecording() {
        if (isRecording) return false;
        if (micClip != null) {
            DestroyImmediate(micClip);
        }

        InGameDebugConsole.WriteLine($"Start recording on {GetMicName()}");
        Debug.Log($"Start recording on {GetMicName()}");
        lastPosition = 0;
        micClip = Microphone.Start(GetMicName(), true, recordingTime, sampleRate);
        isRecording = true;
        OnRecordStarted?.Invoke();
        return true;
    }

    public void StopRecording() {
        if (isRecording) {
            InGameDebugConsole.WriteLine($"Stop recording on {GetMicName()}");
            Debug.Log($"Stop recording on {GetMicName()}");

            Microphone.End(GetMicName());
            isRecording = false;
            OnRecordStopped?.Invoke();
        }
    }

    private void ProcessMicData() {
        int pos = GetMicPosition();
        int diff = pos - lastPosition;
        if (diff < 0) diff += micClip.samples;

        // Not enough samples yet
        if (diff < blockSize) {
            skippedTimeSinceLastChunk += Time.deltaTime;
            return;
        }

        float[] block = new float[blockSize];
        micClip.GetData(block, lastPosition);
        lastPosition = (lastPosition + blockSize) % micClip.samples;

        float rms = ComputeRMS(block);
        micLevel = rms;

        var isVoiceAboveThreshold = rms >= voiceDetectionThreshold;
        if (isVoiceAboveThreshold) {
            // Voice detected
            silenceTime = 0f;
            voiceLevels.Add(rms);

            if (!recordingChunk) {
                Debug.Log($"Voice detected");
                currentVoiceSessionId = Guid.NewGuid().ToString();
                recordingChunk = true;
                chunkBuffer.Clear();
                OnVoiceStarted?.Invoke(currentVoiceSessionId);
            }
        }

        if (recordingChunk) {
            // Include even when no voice is detected. Not every single voice chunk contains voice.
            chunkBuffer.AddRange(block);
        }

        if (!isVoiceAboveThreshold) {
            // Silence
            if (recordingChunk) {
                silenceTime += skippedTimeSinceLastChunk + Time.deltaTime;

                if (silenceTime >= silenceTimeLimit) {
                    // Stop collecting sound and send chunk
                    recordingChunk = false;

                    // Calculate recording duration
                    float recordingDuration = chunkBuffer.Count / (float) sampleRate;

                    bool shouldDiscard = false;
                    if ((recordingDuration - silenceTimeLimit) >= minRecordingDuration) {
                        Debug.Log($"Voice stopped (duration: {recordingDuration:F2}s)");
                    } else {
                        shouldDiscard = true;
                        Debug.Log($"Voice stopped but too short to be processed ({recordingDuration:F2}s)");
                    }
                    float[] finalChunk = chunkBuffer.ToArray();
                    OnVoiceStopped?.Invoke(new MicrophoneRecordingData {
                        VoiceSessionId = currentVoiceSessionId,
                        Data = finalChunk,
                        VoiceLevels = voiceLevels.ToArray(),
                        ShouldDiscard = shouldDiscard
                    });

                    chunkBuffer.Clear();
                    voiceLevels.Clear();
                }
            }
        }
        skippedTimeSinceLastChunk = 0f;
    }

    private float ComputeRMS(float[] data) {
        float sum = 0f;
        for (int i = 0; i < data.Length; i++) {
            float v = data[i];
            sum += v * v;
        }
        return Mathf.Sqrt(sum / data.Length);
    }
}

public class MicrophoneRecordingData {
    public string VoiceSessionId;
    public float[] Data;
    public float[] VoiceLevels;
    public bool ShouldDiscard;
}