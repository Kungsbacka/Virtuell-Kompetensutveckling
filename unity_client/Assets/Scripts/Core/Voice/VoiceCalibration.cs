using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class VoiceCalibration : MonoBehaviour {
    [SerializeField][Range(0f, 1f)] private float topPercentageThreshold = 0.15f;
    [SerializeField] private float aggressiveLevelMultiplier = 1.10f;
    [SerializeField] private float minAggressiveValue = 0.1f;
    [SerializeField][Range(0f, 1f)] private float bottomPercentageThreshold = 0.60f;
    [SerializeField] private float whisperLevelMultiplier = 1.0f;
    [SerializeField] private float maxWhisperValue = 0.035f;

    private AppMicrophone microphone;
    private readonly List<float> micLevelHistory = new();
    private readonly List<Action<float, float, bool>> oneShotCallbacks = new();
    private float currentRecordTime = 0f;
    private float targetRecordTime = 0f;
    private bool hasDetectedVoice = false;

    public bool IsCalibrating => microphone != null && microphone.IsRecording;

    public event Action<float, float> OnCalibrationCompleted;

    private void OnEnable() {
        microphone = ServiceLocator.GetOrFind<AppMicrophone>();
    }

    private void OnDisable() {
        microphone.StopRecording();
    }

    private void Update() {
        if (microphone.IsRecording) {
            if (!hasDetectedVoice && microphone.IsVoiceDetected) {
                hasDetectedVoice = true;
            }
            micLevelHistory.Add(microphone.MicLevel);
            currentRecordTime += Time.deltaTime;
            if (currentRecordTime >= targetRecordTime) {
                StopCalibrateVoice();
                var aggressiveLevel = AnalyzeAggressiveMicLevel();
                var whisperLevel = AnalyzeWhisperMicLevel();
                OnCalibrationCompleted?.Invoke(aggressiveLevel, whisperLevel);
                foreach (var callback in oneShotCallbacks) {
                    callback.Invoke(aggressiveLevel, whisperLevel, hasDetectedVoice);
                }
                oneShotCallbacks.Clear();
            }
        }
    }

    public void StartCalibrateVoice(float recordTime, Action<float, float, bool> onFinished = null) {
        if (onFinished != null) {
            oneShotCallbacks.Add(onFinished);
        }
        if (microphone.IsRecording) {
            return;
        }
        targetRecordTime = recordTime;
        currentRecordTime = 0f;
        hasDetectedVoice = false;
        micLevelHistory.Clear();
        microphone.StartRecording();
    }

    public void StopCalibrateVoice() {
        microphone.StopRecording();
    }

    public float GetCurrentCalibrationProgress() {
        return currentRecordTime / targetRecordTime;
    }

    private float AnalyzeAggressiveMicLevel() {
        var levelsWithVoiceDetected = micLevelHistory
            .Where(level => level > microphone.VoiceDetectionThreshold)
            .ToList();

        if (levelsWithVoiceDetected.Count == 0) {
            return Mathf.Max(microphone.VoiceDetectionThreshold, minAggressiveValue);
        }

        var sortedLevels = levelsWithVoiceDetected
            .OrderByDescending(level => level)
            .ToList();

        var topLevelsCount = Mathf.Max(1, (int) (sortedLevels.Count * topPercentageThreshold));
        var topLevels = sortedLevels
            .Take(topLevelsCount)
            .ToList();

        var averageTopLevel = topLevels.Average();
        var aggressiveThreshold = averageTopLevel * aggressiveLevelMultiplier;

        return Mathf.Max(aggressiveThreshold, minAggressiveValue);
    }

    private float AnalyzeWhisperMicLevel() {
        var levelsWithVoiceDetected = micLevelHistory
            .Where(level => level > microphone.VoiceDetectionThreshold)
            .ToList();

        if (levelsWithVoiceDetected.Count == 0) {
            return 0f;
        } else if (maxWhisperValue <= 0f) {
            return 0f;
        }

        var sortedLevels = levelsWithVoiceDetected
            .OrderBy(level => level)
            .ToList();

        var bottomLevelsCount = Mathf.Max(1, (int) (sortedLevels.Count * bottomPercentageThreshold));
        var bottomLevels = sortedLevels
            .Take(bottomLevelsCount)
            .ToList();

        var averageBottomLevel = bottomLevels.Average();
        var whisperThreshold = averageBottomLevel * whisperLevelMultiplier;

        return Mathf.Min(whisperThreshold, maxWhisperValue);
    }
}