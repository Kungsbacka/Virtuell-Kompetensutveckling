using UnityEngine;
using UnityEngine.Playables;

public class AgentAudioBehaviour : PlayableBehaviour {
    public AudioClip clip;
    public float volume = 1f;

    private BaseAgent agent;
    // Variables for Editor-preview
    private AudioSource previewSource;
    private GameObject previewObj;

    // ---------------------------------------------------------
    // RUNTIME (When the game is actually running)
    // ---------------------------------------------------------
    public override void OnBehaviourPlay(Playable playable, FrameData info) {
        // Only run this if we are in Play Mode
        if (Application.isPlaying) {
            if (agent == null) {
                agent = info.output.GetUserData() as BaseAgent;
            }

            if (agent != null && clip != null) {
                var volumeToUse = agent.AudioVolume * volume;
                var startTime = playable.GetTime() > 0.3f ? (float) playable.GetTime() : 0f;
                if (startTime < clip.length) {
                    _ = agent.PlayAudio(clip.name, volumeToUse, startTime);
                }
            }
        }
    }

    // ---------------------------------------------------------
    // EDITOR (Scrubbing and Preview)
    // ---------------------------------------------------------
    public override void ProcessFrame(Playable playable, FrameData info, object playerData) {
        // If we are playing the game, do nothing here (OnBehaviourPlay handled it)
        if (Application.isPlaying) return;

        // --- Below we are in Edit Mode ---

        var agent = playerData as BaseAgent;
        if (agent == null || clip == null) return;

        double timelineTime = playable.GetTime();
        if (timelineTime > clip.length) return;

        if (previewSource == null) {
            string sourceName = $"EditorPreview_Agent_{agent.AgentName}";
            GameObject existing = GameObject.Find(sourceName);

            if (existing == null) {
                previewObj = new GameObject(sourceName) {
                    hideFlags = HideFlags.HideAndDontSave
                };
                previewSource = previewObj.AddComponent<AudioSource>();
                previewSource.playOnAwake = false;
                previewSource.spatialBlend = 1.0f;
            } else {
                previewObj = existing;
                previewSource = existing.GetComponent<AudioSource>();
            }
        }

        previewSource.volume = volume;

        if (previewSource.clip != clip) previewSource.clip = clip;

        if (!previewSource.isPlaying && info.effectivePlayState == PlayState.Playing) previewSource.Play();

        // Force the time to follow the timeline (with a small threshold for performance/audio quality)
        if (Mathf.Abs(previewSource.time - (float) timelineTime) > 0.01f) {
            previewSource.time = (float) timelineTime;
        }
    }

    public override void OnBehaviourPause(Playable playable, FrameData info) {
        StopAudio();
    }

    public override void OnGraphStop(Playable playable) {
        StopAudio();
        CleanupPreview();
    }

    private void StopAudio() {
        if (!Application.isPlaying && previewSource != null) {
            previewSource.Stop();
        }
    }

    private void CleanupPreview() {
        if (previewObj != null) {
            // DestroyImmediate must be used in Edit Mode
            Object.DestroyImmediate(previewObj);
        }
    }
}