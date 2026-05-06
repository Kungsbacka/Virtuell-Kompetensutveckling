using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Manages audio clip loading and caching
/// </summary>
public class AudioClipManager : MonoBehaviour {
    [Header("Audio Clip Configuration")]
    [SerializeField] private float cacheTimeout = 300f; // 5 minutes
    
    private readonly Dictionary<string, float> clipLoadTimes = new();
    private readonly Dictionary<string, AudioClip> persistentCache = new();
    
    private void Start() {
        InitializeClipManager();
    }
    
    private void InitializeClipManager() {
        // Clean up old clips periodically
        InvokeRepeating(nameof(CleanupOldClips), cacheTimeout, cacheTimeout);
    }
    
    public AudioClip LoadAudioClip(string clipPath) {
        // Check persistent cache first
        if (persistentCache.ContainsKey(clipPath)) {
            return persistentCache[clipPath];
        }
        
        // Load from Resources
        var clip = Resources.Load<AudioClip>(clipPath);
        if (clip != null) {
            persistentCache[clipPath] = clip;
            clipLoadTimes[clipPath] = Time.time;
        }
        
        return clip;
    }
    
    public async Task<AudioClip> LoadAndCacheClip(string clipPath) {
        var clip = LoadAudioClip(clipPath);
        if (clip != null) {
            await Task.Yield(); // Allow other tasks to run
        }
        return clip;
    }
    
    public bool IsClipCached(string clipPath) {
        return persistentCache.ContainsKey(clipPath);
    }
    
    public void UnloadClip(string clipPath) {
        if (persistentCache.ContainsKey(clipPath)) {
            var clip = persistentCache[clipPath];
            if (clip != null) {
                Resources.UnloadAsset(clip);
            }
            persistentCache.Remove(clipPath);
            clipLoadTimes.Remove(clipPath);
        }
    }
    
    public void UnloadAllClips() {
        foreach (var clip in persistentCache.Values) {
            if (clip != null) {
                Resources.UnloadAsset(clip);
            }
        }
        persistentCache.Clear();
        clipLoadTimes.Clear();
    }
    
    private void CleanupOldClips() {
        var currentTime = Time.time;
        var clipsToRemove = new List<string>();
        
        foreach (var kvp in clipLoadTimes) {
            if (currentTime - kvp.Value > cacheTimeout) {
                clipsToRemove.Add(kvp.Key);
            }
        }
        
        foreach (var clipPath in clipsToRemove) {
            UnloadClip(clipPath);
        }
    }

}
