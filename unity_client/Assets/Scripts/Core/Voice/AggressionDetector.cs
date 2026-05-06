using UnityEngine;
using System;

/// <summary>
/// Analyzes voice data for aggression patterns using RMS (Root Mean Square) voice levels.
/// 
/// Detection Logic:
/// The detector uses three independent conditions to determine aggression:
/// 1. Percentage threshold: A minimum percentage of all samples must exceed the aggressive threshold
/// 2. Consecutive samples: A minimum number of consecutive samples must exceed the threshold (indicates sustained aggression)
/// 3. Total samples: A minimum total number of samples must exceed the threshold (indicates overall aggression level)
/// 
/// For robust detection and to avoid false positives from single spikes, at least TWO of these three
/// conditions must be met. Alternatively, if the percentage of aggressive samples is 50% or higher,
/// the detection is considered valid regardless of the other conditions.
/// 
/// The aggressive threshold is retrieved from SceneTransitionData.GetAggressiveLevel().
/// </summary>
public class AggressionDetector : MonoBehaviour {
    [Header("Aggression Detection Settings")]
    [Tooltip("Minimum percentage (0..1) of voice level samples that must exceed the aggressive threshold")]
    [Range(0f, 1f)]
    [SerializeField] private float aggressiveSamplesPercentage = 0.15f;

    [Tooltip("Minimum number of consecutive samples exceeding threshold to trigger aggression detection")]
    [SerializeField] private int minConsecutiveSamples = 3;

    [Tooltip("Minimum total number of samples that must exceed threshold (regardless of consecutiveness)")]
    [SerializeField] private int minTotalAggressiveSamples = 5;

    public event Action OnAggressiveVoiceDetected;

    /// <summary>
    /// Analyzes voice level data (RMS values) and determines if it contains aggressive speech
    /// </summary>
    /// <param name="voiceLevels">Array of RMS values representing voice levels over time</param>
    /// <returns>True if the voice levels indicate aggressive speech based on threshold settings</returns>
    public bool IsAggressive(float[] voiceLevels) {
        if (voiceLevels == null || voiceLevels.Length == 0) {
            return false;
        }

        float aggressiveThreshold = SceneTransitionData.GetAggressiveLevel();

        // If threshold is not set or invalid, cannot determine aggression
        if (aggressiveThreshold <= 0f) {
            return false;
        }

        int totalSamples = voiceLevels.Length;
        int aggressiveSamples = 0;
        int maxConsecutiveAggressive = 0;
        int currentConsecutive = 0;

        // Analyze each voice level sample
        for (int i = 0; i < totalSamples; i++) {
            if (voiceLevels[i] >= aggressiveThreshold) {
                aggressiveSamples++;
                currentConsecutive++;
                maxConsecutiveAggressive = Mathf.Max(maxConsecutiveAggressive, currentConsecutive);
            } else {
                currentConsecutive = 0;
            }
        }

        // Need at least some samples to make a determination
        if (totalSamples == 0) {
            return false;
        }

        // Calculate percentage of aggressive samples
        float aggressivePercentage = (float) aggressiveSamples / totalSamples;

        // Check multiple conditions for robust detection:
        // 1. At least a certain percentage of samples exceed threshold
        // 2. At least a minimum number of consecutive samples exceed threshold (indicates sustained aggression)
        // 3. At least a minimum total number of samples exceed threshold (indicates overall aggression level)
        bool meetsPercentageThreshold = aggressivePercentage >= aggressiveSamplesPercentage;
        bool meetsConsecutiveThreshold = maxConsecutiveAggressive >= minConsecutiveSamples;
        bool meetsTotalThreshold = aggressiveSamples >= minTotalAggressiveSamples;

        // Count how many of the three conditions are met
        int conditionsMet = 0;
        if (meetsPercentageThreshold) conditionsMet++;
        if (meetsConsecutiveThreshold) conditionsMet++;
        if (meetsTotalThreshold) conditionsMet++;


        // Detection requires at least TWO of the three conditions to be met.
        // This prevents false positives from single spikes or brief anomalies.
        // Exception: If 50% or more of samples are aggressive, accept it regardless
        // of other conditions (indicates very high overall aggression level).
        var isAggressive = conditionsMet >= 2 || aggressivePercentage >= 0.5f;
        if (isAggressive) {
            Debug.Log($"Aggressive percentage: {aggressivePercentage}, consecutive samples: {maxConsecutiveAggressive}, total samples: {aggressiveSamples}, threshold: {aggressiveThreshold}. Aggressive detected: {isAggressive}");
            InGameDebugConsole.WriteLine($"AGGRESSIVE DETECTED");
            OnAggressiveVoiceDetected?.Invoke();
        }
        return isAggressive;
    }
}

