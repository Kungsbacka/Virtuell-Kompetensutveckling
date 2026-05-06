using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Action for stopping all timelines
/// </summary>
[Serializable]
public class StopTimelinesAction : BaseAction {

    public StopTimelinesAction() {
    }

    protected override void OnCancel() {
        // Not relevant
    }

    public override async Task ExecuteAsync() {
        var timelines = GameObject.FindObjectsByType<PlayableDirector>(FindObjectsSortMode.None);
        foreach (var timeline in timelines) {
            timeline.Stop();
        }
    }
}
