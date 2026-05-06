using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for playing animations on GameObjects
/// </summary>
[Serializable]
public class AnimationAction : BaseAction {
    [Header("Animation Settings")]
    public string targetName; // Name of the GameObject to animate
    public string animationName;
    public float delay = 0f;
    public bool waitForCompletion = true;
    private bool isStarted = false;

    public AnimationAction() {
        targetName = "";
        animationName = "";
    }

    public AnimationAction(string targetName, string animationName, float delay = 0f, bool waitForCompletion = true) {
        this.targetName = targetName;
        this.animationName = animationName;
        this.delay = delay;
        this.waitForCompletion = waitForCompletion;
    }

    public override async Task ExecuteAsync() {
        if (string.IsNullOrEmpty(targetName) || string.IsNullOrEmpty(animationName)) {
            Debug.LogWarning("AnimationAction: Target name or animation name not specified");
            return;
        }

        if (delay > 0) {
            await Task.Delay((int) (delay * 1000));
        }

        if (isCancelled) {
            return;
        }

        GameObject target = GameObject.Find(targetName);
        if (target == null) {
            Debug.LogError($"AnimationAction: Target GameObject '{targetName}' not found");
            return;
        }

        if (!target.TryGetComponent<Animator>(out var animator)) {
            Debug.LogError($"AnimationAction: Animator component not found on '{targetName}'");
            return;
        }

        try {
            animator.Play(animationName);
            isStarted = true;
            Debug.Log($"AnimationAction: Playing animation '{animationName}' on '{targetName}'");

            if (waitForCompletion) {
                await WaitForAnimationComplete(animator);
            }
        } catch (Exception ex) {
            Debug.LogError($"AnimationAction: Failed to play animation '{animationName}' on '{targetName}': {ex.Message}");
            throw;
        }
    }

    protected override void OnCancel() {
        if (!isStarted) {
            return;
        }
        GameObject target = GameObject.Find(targetName);
        if (target == null) {
            Debug.LogError($"AnimationAction: Target GameObject '{targetName}' not found");
            return;
        }

        if (!target.TryGetComponent<Animator>(out var animator)) {
            Debug.LogError($"AnimationAction: Animator component not found on '{targetName}'");
            return;
        }

        animator.StopPlayback();
    }

    private async Task WaitForAnimationComplete(Animator animator) {
        // Wait for the animation to start
        await Task.Delay(60);

        // Wait for the animation to complete
        while (animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1.0f) {
            await Task.Delay(50);
        }
    }
}
