using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for stopping audio
/// </summary>
[Serializable]
public class StopSoundAction : BaseAction {
    public string audioClipName;
    public float fadeOutDuration = 0f;
    public float delay = 0f;
    private bool isStarted = false;

    public StopSoundAction() {
        audioClipName = "";
        fadeOutDuration = 0f;
        delay = 0f;
    }

    public StopSoundAction(string audioClipName, float fadeOutDuration = 0f, float delay = 0f) {
        this.audioClipName = audioClipName;
        this.fadeOutDuration = fadeOutDuration;
        this.delay = delay;
    }

    public override async Task ExecuteAsync() {
        if (string.IsNullOrEmpty(audioClipName)) {
            Debug.LogWarning("AmbientAction: No audio clip name specified");
            return;
        }

        if (delay > 0) {
            await Task.Delay((int) (delay * 1000));
        }

        if (isCancelled) {
            return;
        }

        var audioManager = ServiceLocator.GetOrFind<AudioManager>();
        if (audioManager == null) {
            Debug.LogError("StopSoundAction: AudioManager not found");
            return;
        }

        try {
            await audioManager.StopBackground(audioClipName, fadeOutDuration);
            isStarted = true;
            Debug.Log($"StopSoundAction: Stopping audio '{audioClipName}' with fade out duration {fadeOutDuration}");
        } catch (Exception ex) {
            Debug.LogError($"StopSoundAction: Failed to stop audio '{audioClipName}': {ex.Message}");
            throw;
        }
    }

    protected override void OnCancel() {
        if (!isStarted) {
            return;
        }
        var audioManager = ServiceLocator.GetOrFind<AudioManager>();
        if (audioManager == null) {
            Debug.LogError("StopSoundAction: AudioManager not found");
            return;
        }
        // Stop immediately without fading
        _ = audioManager.StopBackground(audioClipName);
    }
}
