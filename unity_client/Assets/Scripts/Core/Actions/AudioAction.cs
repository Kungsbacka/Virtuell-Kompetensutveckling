using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for playing any audio
/// </summary>
[Serializable]
public class AudioAction : BaseAction {
    [Header("Audio Settings")]
    public string audioClipName;
    public float volume = 1f;
    public bool loop = false;
    public float fadeInDuration = 0f;
    public float delay = 0f;
    private bool isStarted = false;

    public AudioAction() {
        audioClipName = "";
        volume = 1f;
        loop = false;
    }

    public AudioAction(string audioClipName, float volume = 1f, float fadeInDuration = 0f, bool loop = false, float delay = 0f) {
        this.audioClipName = audioClipName;
        this.volume = volume;
        this.fadeInDuration = fadeInDuration;
        this.loop = loop;
        this.delay = delay;
    }

    public override async Task ExecuteAsync() {
        if (string.IsNullOrEmpty(audioClipName)) {
            Debug.LogWarning("AudioAction: No audio clip name specified");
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
            Debug.LogError("AudioAction: AudioManager not found");
            return;
        }

        try {
            if (audioManager.IsBackgroundPlaying(audioClipName)) {
                audioManager.SetBackgroundVolume(audioClipName, volume, fadeInDuration);
            } else {
                await audioManager.PlayBackground(audioClipName, volume, fadeInDuration, loop);
            }
            isStarted = true;
            Debug.Log($"AudioAction: Playing audio '{audioClipName}' with volume {volume}, loop: {loop}");
        } catch (Exception ex) {
            Debug.LogError($"AudioAction: Failed to play audio '{audioClipName}': {ex.Message}");
            throw;
        }
    }

    protected override void OnCancel() {
        if (!isStarted) {
            return;
        }
        var audioManager = ServiceLocator.GetOrFind<AudioManager>();
        if (audioManager == null) {
            Debug.LogError("AudioAction: AudioManager not found");
            return;
        }
        _ = audioManager.StopBackground(audioClipName);
    }
}
