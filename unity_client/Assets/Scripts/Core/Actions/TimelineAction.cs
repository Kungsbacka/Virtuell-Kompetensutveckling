using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Action for playing animations on GameObjects
/// </summary>
[Serializable]
public class TimelineAction : BaseAction {
    [Header("Timeline Settings")]
    public string gameObjectName; // Name of the GameObject containing the Playable Director
    public PlayableDirector playableDirector;
    public float delay = 0f;

    public TimelineAction() {
        gameObjectName = "";
    }

    public TimelineAction(string gameObjectName, float delay = 0f) {
        this.gameObjectName = gameObjectName;
        this.delay = delay;
    }

    public TimelineAction(PlayableDirector playableDirector, float delay = 0f) {
        this.playableDirector = playableDirector;
        this.delay = delay;
    }

    protected override void OnCancel() {
        playableDirector.Stop();
    }

    public override async Task ExecuteAsync() {
        if (string.IsNullOrEmpty(gameObjectName) && playableDirector == null) {
            Debug.LogWarning("TimelineAction: gameObjectName or playableDirector not specified");
            return;
        }

        if (playableDirector == null) {
            GameObject gameObject = GameObject.Find(gameObjectName);
            if (gameObject == null) {
                Debug.LogError($"TimelineAction: GameObject '{gameObjectName}' not found");
                return;
            }

            if (!gameObject.TryGetComponent(out playableDirector)) {
                Debug.LogError($"TimelineAction: PlayableDirector component not found on GameObject'{gameObjectName}'");
                return;
            }
        }

        if (delay > 0) {
            await Task.Delay((int) (delay * 1000));
        }

        if (isCancelled) {
            return;
        }

        try {
            playableDirector.Play();
            Debug.Log($"TimelineAction: Playing playableDirector '{playableDirector.name}'");
        } catch (Exception ex) {
            Debug.LogError($"TimelineAction: Failed to play playableDirector '{playableDirector.name}: {ex.Message}");
            throw;
        }

        // A finished timeline is paused on time 0f
        while (playableDirector.state == PlayState.Playing || (playableDirector.state == PlayState.Paused && playableDirector.time != 0f)) {
            await Task.Delay(60);
        }
    }
}
