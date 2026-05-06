using System;
using UnityEngine;

/// <summary>
/// Analyzes voice data for whisper patterns using RMS (Root Mean Square) voice levels.
/// 
/// Detection Logic:
/// The detector uses two conditions to determine whispering:
/// 1. The average (mean) of the entire recording must be below the whisper threshold
/// 2. A minimum percentage of all samples must be below the whisper threshold
/// 
/// The whisper threshold is retrieved from SceneTransitionData.GetWhisperLevel().
/// </summary>
public class WhisperDetector : MonoBehaviour {
    [Header("Whisper Detection Settings")]
    [Tooltip("Minimum percentage (0..1) of voice level samples that must be below the whisper threshold")]
    [Range(0f, 1f)]
    [SerializeField] private float whisperSamplesPercentage = 0.6f;

    private AppMicrophone microphone;

    public event Action OnWhisperDetected;

    private void OnEnable() {
        microphone = ServiceLocator.GetOrFind<AppMicrophone>();
    }

    /// <summary>
    /// Analyzes voice level data (RMS values) and determines if it contains whispering
    /// </summary>
    /// <param name="voiceLevels">Array of RMS values representing voice levels over time</param>
    /// <returns>True if the voice levels indicate whispering based on threshold settings</returns>
    public bool IsWhisper(float[] voiceLevels) {
        if (voiceLevels == null || voiceLevels.Length == 0 || microphone == null) {
            return false;
        }

        float whisperThreshold = SceneTransitionData.GetWhisperLevel();

        float voiceDetectionThreshold = microphone.VoiceDetectionThreshold;
        if (whisperThreshold < voiceDetectionThreshold) {
            return false;
        }
        int totalSamples = voiceLevels.Length;
        int whisperSamples = 0;
        float sumLevels = 0f;

        // Analyze each voice level sample
        for (int i = 0; i < totalSamples; i++) {
            var level = voiceLevels[i];
            sumLevels += level;
            if (level <= whisperThreshold) {
                whisperSamples++;
            }
        }

        // Need at least some samples to make a determination
        if (totalSamples == 0) {
            return false;
        }

        // Calculate percentage of whisper samples
        float whisperPercentage = (float) whisperSamples / totalSamples;

        // Mean of entire recording must be below threshold
        float averageLevel = sumLevels / totalSamples;

        bool meetsMeanThreshold = averageLevel < whisperThreshold;
        bool meetsPercentageThreshold = whisperPercentage >= whisperSamplesPercentage;

        var isWhispering = meetsMeanThreshold && meetsPercentageThreshold;
        if (isWhispering) {
            OnWhisperDetected?.Invoke();
        }
        return isWhispering;
    }
}
