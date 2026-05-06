using System.Threading.Tasks;
using UnityEngine;

public class AmbientSound : MonoBehaviour {
    [Header("Audio Settings")]
    [SerializeField] private AudioClip clip = null;
    [SerializeField] private float volume = 1f;
    [SerializeField] private bool loop = true;
    [SerializeField] private float fadeInDuration = 0f;
    [SerializeField] private bool playOnStart = true;

    private AudioManager audioManager;

    private void Awake() {
        audioManager = ServiceLocator.GetOrFind<AudioManager>();
    }

    private async void Start() {
        if (playOnStart) {
            await Play();
        }
    }

    public async Task Play() {
        await audioManager.PlayBackground(clip.name, volume, fadeInDuration, loop);
    }

    public async Task Stop(float fadeOutDuration = 0f) {
        await audioManager.StopBackground(clip.name, fadeOutDuration);
    }

    public void SetVolume(float newVolume, float fadeDuration = 0f) {
        volume = Mathf.Clamp01(newVolume);
        audioManager.SetBackgroundVolume(clip.name, volume, fadeDuration);
    }
}
