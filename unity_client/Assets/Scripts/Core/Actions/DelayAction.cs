using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Action for creating delays in action sequences
/// </summary>
[Serializable]
public class DelayAction : BaseAction {
    [Header("Delay Settings")]
    public float delay = 1f;

    public DelayAction() {
        delay = 1f;
    }

    public DelayAction(float delay) {
        this.delay = delay;
    }

    public override async Task ExecuteAsync() {
        if (delay <= 0) {
            Debug.LogWarning("DelayAction: Delay must be greater than 0");
            return;
        }

        await Task.Delay((int)(delay * 1000));
    }

    protected override void OnCancel() {
        // No need for this behaviour as for now
    }
}
