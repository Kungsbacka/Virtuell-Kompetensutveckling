using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Minimal audio manager for background audio.
/// </summary>
public class AudioManager : MonoBehaviour {
    [Header("Audio System References")]
    [SerializeField] private AudioClipManager clipManager;

    private readonly Dictionary<string, BackgroundEntry> backgroundSources = new();
    private readonly Dictionary<string, Coroutine> backgroundFades = new();

    private IAudioPathResolver pathResolver;

    private class BackgroundEntry {
        public string clipName;
        public AudioSource source;
        public float baseVolume;
    }

    private void Awake() {
        InitializeAudioSystems();
    }

    private void Update() {
        CleanupFinishedBackgroundAudio();
    }

    private void InitializeAudioSystems() {
        if (clipManager == null) {
            clipManager = ServiceLocator.GetOrFind<AudioClipManager>();
        }
        if (clipManager == null) {
            Debug.LogError("AudioManager: AudioClipManager not found");
            return;
        }

        if (pathResolver == null) {
            pathResolver = ServiceLocator.GetOrFind<IAudioPathResolver>();
        }
    }

    public async Task<bool> PlayBackground(string clipName, float volume = 1f, float fadeIn = 0f, bool loop = true) {
        if (string.IsNullOrEmpty(clipName)) {
            Debug.LogWarning("AudioManager: PlayBackground missing clip name");
            return false;
        }

        if (clipManager == null) {
            clipManager = ServiceLocator.GetOrFind<AudioClipManager>();
        }

        if (pathResolver == null) {
            pathResolver = ServiceLocator.GetOrFind<IAudioPathResolver>();
        }

        var clipPath = pathResolver != null ? pathResolver.GetBackgroundClipPath(clipName) : clipName;
        var audioClip = await clipManager.LoadAndCacheClip(clipPath);
        if (audioClip == null) {
            Debug.LogWarning($"AudioManager: Background clip not found at '{clipPath}'");
            return false;
        }

        var entry = GetOrCreateBackgroundEntry(clipName);
        entry.baseVolume = Mathf.Clamp01(volume);
        entry.source.clip = audioClip;
        entry.source.loop = loop;
        entry.source.spatialize = false;
        entry.source.spatialBlend = 0f;
        entry.source.Play();

        if (fadeIn > 0f) {
            entry.source.volume = 0f;
            StartBackgroundFade(clipName, entry.source, entry.baseVolume, fadeIn, stopAfter: false);
        } else {
            entry.source.volume = entry.baseVolume;
        }

        return true;
    }

    public async Task StopBackground(string clipName, float fadeOut = 0f) {
        if (string.IsNullOrEmpty(clipName)) {
            return;
        }

        if (!backgroundSources.TryGetValue(clipName, out var entry)) {
            return;
        }

        if (fadeOut > 0f) {
            StartBackgroundFade(clipName, entry.source, 0f, fadeOut, stopAfter: true);
            await Task.Yield();
            return;
        }

        entry.source.Stop();
        CleanupBackgroundEntry(clipName);
    }

    public void SetBackgroundVolume(string clipName, float volume, float fade = 0f) {
        if (!backgroundSources.TryGetValue(clipName, out var entry)) {
            return;
        }

        entry.baseVolume = Mathf.Clamp01(volume);
        if (fade > 0f) {
            StartBackgroundFade(clipName, entry.source, entry.baseVolume, fade, stopAfter: false);
        } else {
            entry.source.volume = entry.baseVolume;
        }
    }

    public bool IsBackgroundPlaying(string clipName) {
        if (backgroundSources.TryGetValue(clipName, out var entry)) {
            return entry.source != null && entry.source.isPlaying;
        }
        return false;
    }

    public void StopAllBackground(float fadeOut = 0f) {
        var clips = new List<string>(backgroundSources.Keys);
        foreach (var clipName in clips) {
            if (fadeOut > 0f) {
                _ = StopBackground(clipName, fadeOut);
            } else if (backgroundSources.TryGetValue(clipName, out var entry)) {
                entry.source.Stop();
                CleanupBackgroundEntry(clipName);
            }
        }
    }

    public void MuteBackgroundAndFadeIn(float fadeInDuration = 0f, float mutedDuration = 0f) {
        foreach (var kvp in backgroundSources) {
            var clipName = kvp.Key;
            var entry = kvp.Value;
            var originalVolume = entry.baseVolume;
            entry.source.volume = 0f;
            StartBackgroundFade(clipName, entry.source, originalVolume, fadeInDuration, stopAfter: false, delay: mutedDuration);
        }
    }

    private BackgroundEntry GetOrCreateBackgroundEntry(string clipName) {
        if (backgroundSources.TryGetValue(clipName, out var existing)) {
            return existing;
        }

        var sourceGO = new GameObject($"BackgroundAudio_{clipName}");
        sourceGO.transform.SetParent(transform);
        var audioSource = sourceGO.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialize = false;
        audioSource.spatialBlend = 0f;

        var entry = new BackgroundEntry {
            clipName = clipName,
            source = audioSource,
            baseVolume = 1f
        };
        backgroundSources[clipName] = entry;
        return entry;
    }

    private void CleanupBackgroundEntry(string clipName) {
        if (!backgroundSources.TryGetValue(clipName, out var entry)) {
            return;
        }

        if (entry.source != null) {
            entry.source.Stop();
            Destroy(entry.source.gameObject);
        }
        backgroundSources.Remove(clipName);
        if (backgroundFades.TryGetValue(clipName, out var fade)) {
            StopCoroutine(fade);
            backgroundFades.Remove(clipName);
        }
    }

    private void StartBackgroundFade(string clipName, AudioSource source, float targetVolume, float duration, bool stopAfter, float delay = 0f) {
        if (backgroundFades.TryGetValue(clipName, out var existing)) {
            StopCoroutine(existing);
        }
        backgroundFades[clipName] = StartCoroutine(FadeVolume(clipName, source, targetVolume, duration, stopAfter, delay));
    }

    private IEnumerator FadeVolume(string clipName, AudioSource source, float targetVolume, float duration, bool stopAfter, float delay) {
        if (delay > 0f) {
            yield return new WaitForSeconds(delay);
        }
        if (source == null) {
            yield break;
        }

        var startVolume = source.volume;
        if (duration <= 0f) {
            source.volume = targetVolume;
        } else {
            var elapsed = 0f;
            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                source.volume = Mathf.Lerp(startVolume, targetVolume, t);
                yield return null;
            }
        }

        if (stopAfter) {
            source.Stop();
            if (backgroundFades.ContainsKey(clipName)) {
                backgroundFades.Remove(clipName);
            }
            CleanupBackgroundEntry(clipName);
        } else if (backgroundFades.ContainsKey(clipName)) {
            backgroundFades.Remove(clipName);
        }
    }

    private void CleanupFinishedBackgroundAudio() {
        if (backgroundSources.Count == 0) {
            return;
        }

        var toRemove = new List<string>();
        foreach (var kvp in backgroundSources) {
            var source = kvp.Value.source;
            if (source != null && !source.isPlaying && !source.loop) {
                toRemove.Add(kvp.Key);
            }
        }

        foreach (var clipName in toRemove) {
            CleanupBackgroundEntry(clipName);
        }
    }
}
