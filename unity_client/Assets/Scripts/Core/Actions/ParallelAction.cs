using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Wrapper for running multiple Actionables in parallel
/// </summary>
[Serializable]
public class ParallelAction : BaseAction {
    public IActionable[] actions;

    public ParallelAction(params IActionable[] actions) {
        this.actions = actions;
    }

    public override async Task ExecuteAsync() {
        if (actions == null || actions.Length == 0) {
            return;
        }

        // Create tasks for all actions in the parallel group
        var tasks = new List<Task>();
        foreach (var action in actions) {
            if (action != null) {
                if (isCancelled) {
                    return;
                }
                tasks.Add(action.ExecuteAsync());
            }
        }

        // Wait for all actions to complete
        await Task.WhenAll(tasks);
    }

    protected override void OnCancel() {
        foreach (var action in actions) {
            action?.Cancel();
        }
    }
}
