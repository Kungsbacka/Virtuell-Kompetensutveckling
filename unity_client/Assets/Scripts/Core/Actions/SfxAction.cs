using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for playing sfx audio
/// </summary>
[Serializable]
public class SfxAction : BaseAction {
    [Header("Sfx Audio Settings")]
    public string audioClipName;
    public float volume = 1f;
    public float fadeInDuration = 0f;
    public float delay = 0f;
    private bool isStarted = false;

    public SfxAction() {
        audioClipName = "";
        volume = 1f;
    }

    public SfxAction(string audioClipName, float volume = 1f, float fadeInDuration = 0f, float delay = 0f) {
        this.audioClipName = audioClipName;
        this.volume = volume;
        this.fadeInDuration = fadeInDuration;
        this.delay = delay;
    }

    public override async Task ExecuteAsync() {
        if (string.IsNullOrEmpty(audioClipName)) {
            Debug.LogWarning("SfxAction: No audio clip name specified");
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
            Debug.LogError("SfxAction: AudioManager not found");
            return;
        }

        try {
            Debug.Log($"SfxAction: Playing sfx audio '{audioClipName}' with volume {volume}, fade in duration: {fadeInDuration}");
            isStarted = true;
            await audioManager.PlayBackground(audioClipName, volume, fadeInDuration, loop: false);
        } catch (Exception ex) {
            Debug.LogError($"SfxAction: Failed to play sfx audio '{audioClipName}': {ex.Message}");
            throw;
        }
    }

    protected override void OnCancel() {
        if (!isStarted) {
            return;
        }
        var audioManager = ServiceLocator.GetOrFind<AudioManager>();
        if (audioManager == null) {
            Debug.LogError("AmbientAction: AudioManager not found");
            return;
        }
        _ = audioManager.StopBackground(audioClipName);
    }
}
