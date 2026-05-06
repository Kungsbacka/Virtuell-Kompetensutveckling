using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for playing ambient audio
/// </summary>
[Serializable]
public class AmbientAction : BaseAction {
    [Header("Ambient Audio Settings")]
    public string audioClipName;
    public float volume = 1f;
    public bool loop = true;
    public float fadeInDuration = 0f;
    public float delay = 0f;
    private bool isStarted = false;

    public AmbientAction() {
        audioClipName = "";
        volume = 1f;
        loop = true;
    }

    public AmbientAction(string audioClipName, float volume = 1f, float fadeInDuration = 0f, bool loop = true, float delay = 0f) {
        this.audioClipName = audioClipName;
        this.volume = volume;
        this.fadeInDuration = fadeInDuration;
        this.loop = loop;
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
            Debug.LogError("AmbientAction: AudioManager not found");
            return;
        }

        try {
            if (audioManager.IsBackgroundPlaying(audioClipName)) {
                audioManager.SetBackgroundVolume(audioClipName, volume, fadeInDuration);
            } else {
                await audioManager.PlayBackground(audioClipName, volume, fadeInDuration, loop);
            }
            isStarted = true;
            Debug.Log($"AmbientAction: Playing ambient audio '{audioClipName}' with volume {volume}, loop: {loop}");
        } catch (Exception ex) {
            Debug.LogError($"AmbientAction: Failed to play ambient audio '{audioClipName}': {ex.Message}");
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
