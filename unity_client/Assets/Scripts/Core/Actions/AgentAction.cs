using System;
using System.Threading.Tasks;

/// <summary>
/// Types of actions a agent can perform
/// </summary>
public enum AgentActionType {
    None,
    PlayAudio,
    PlayAnimation,
    MoveToPosition,
    Teleport,
    TriggerAnimation,
    Wave,
    LookAtCamera,
    ShutUp
}

/// <summary>
/// Represents an action to be performed by a agent
/// </summary>
[Serializable]
public class AgentAction : BaseAction {
    public string agentName;
    public AgentActionType actionType;
    public string actionData; // Additional data like audio clip name, animation name, etc.
    public float delay = 0f;
    public bool awaitCompletion = true;

    public AgentAction() {
        actionType = AgentActionType.None;
    }

    public AgentAction(string agentName, AgentActionType actionType, string actionData = "", float delay = 0f, bool awaitCompletion = true) {
        this.agentName = agentName;
        this.actionType = actionType;
        this.actionData = actionData;
        this.delay = delay;
        this.awaitCompletion = awaitCompletion;
    }

    protected override void OnCancel() {
        // No need for this behaviour as for now
    }

    public override async Task ExecuteAsync() {
        if (delay > 0) {
            await Task.Delay((int) (delay * 1000));
        }

        if (isCancelled) {
            return;
        }

        var agentManager = ServiceLocator.GetOrFind<AgentManager>();
        if (awaitCompletion) {
            await agentManager.ExecuteAgentAction(this);
        } else {
            _ = agentManager.ExecuteAgentAction(this);
        }
    }
}
