using System;
using System.Threading.Tasks;

[Serializable]
public class StopAgentSoundsAction : BaseAction {

    protected override void OnCancel() {
        // No need for this behaviour as for now
    }

    public override async Task ExecuteAsync() {
        var agentManager = ServiceLocator.GetOrFind<AgentManager>();
        foreach (var agent in agentManager.AgentsIncludingDummy) {
            agent.StopPlayingAudio();
        }
    }
}
