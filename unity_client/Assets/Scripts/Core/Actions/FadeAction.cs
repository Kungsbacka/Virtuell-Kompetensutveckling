using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for fading the canvas in or out using CanvasFader.
/// </summary>
[Serializable]
public class FadeAction : BaseAction {
    [Header("Fade Settings")]
    public bool fadeIn = true;
    public float duration = 1f;
    public bool awaitCompletion = false;

    public FadeAction() { }

    public FadeAction(bool fadeIn, float duration = 1f, bool awaitCompletion = false) {
        this.fadeIn = fadeIn;
        this.duration = duration;
        this.awaitCompletion = awaitCompletion;
    }

    public override async Task ExecuteAsync() {
        if (isCancelled) {
            return;
        }

        var canvasFader = ServiceLocator.GetOrFind<CanvasFader>();
        if (canvasFader == null) {
            Debug.LogError("FadeAction: CanvasFader not found in ServiceLocator. Register it in ServiceInitializer.");
            return;
        }

        if (awaitCompletion) {
            if (fadeIn) {
                await canvasFader.FadeIn(duration);
            } else {
                await canvasFader.FadeOut(duration);
            }
        } else {
            if (fadeIn) {
                _ = canvasFader.FadeIn(duration);
            } else {
                _ = canvasFader.FadeOut(duration);
            }
        }
    }

    protected override void OnCancel() {
    }
}
