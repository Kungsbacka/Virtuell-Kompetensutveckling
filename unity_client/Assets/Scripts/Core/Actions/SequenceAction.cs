using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Wrapper for running multiple Actionables in sequence
/// </summary>
[Serializable]
public class SequenceAction : BaseAction {
    public IActionable[] actions;
    public List<IActionable> runningActions = new();

    public SequenceAction(params IActionable[] actions) {
        this.actions = actions;
    }

    protected override void OnCancel() {
        foreach (var action in runningActions) {
            action.Cancel();
        }
        runningActions.Clear();
    }

    public override async Task ExecuteAsync() {
        if (actions == null || actions.Length == 0) {
            return;
        }

        foreach (var action in actions) {
            if (action != null) {
                if (isCancelled) {
                    return;
                }
                runningActions.Add(action);
                await action.ExecuteAsync();
                runningActions.Remove(action);
            }
        }
    }
}
