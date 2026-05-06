using System;
using System.Collections.Generic;
using Unity.GraphToolkit.Editor;
using UnityEngine;

public interface IMenuActionNode {
    RuntimeActionNode EvaluateMenuActionNode(Dictionary<INode, string> nodeIdMap);
}

[Serializable]
public class VoiceCalibrationNode : Node, IMenuActionNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort<float>("CalibrateDuration").WithDisplayName("Calibrate voice duration").Build();
        context.AddOutputPort<RuntimeCalibrateVoiceNode>("Action").Build();
        context.AddOutputPort("success").WithDisplayName("On satisfied").Build();
        context.AddOutputPort("fail").WithDisplayName("On not satisfied").Build();
    }

    public RuntimeActionNode EvaluateMenuActionNode(Dictionary<INode, string> nodeIdMap) {
        return new RuntimeCalibrateVoiceNode {
            CalibrateVoiceDuration = MainMenuGraph.ResolvePortValue<float>(GetInputPortByName("CalibrateDuration")),
            OnSuccessNodeId = MainMenuGraph.GetOutputNodeId(this, "success", nodeIdMap),
            OnFailNodeId = MainMenuGraph.GetOutputNodeId(this, "fail", nodeIdMap),
        };
    }
}

[Serializable]
public class TimerNode : Node, IMenuActionNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort<float>("Delay").WithDisplayName("Timer (s)").Build();
        context.AddOutputPort<RuntimeTimerNode>("Action").Build();
        context.AddOutputPort("out").WithDisplayName("On finish").Build();
    }

    public RuntimeActionNode EvaluateMenuActionNode(Dictionary<INode, string> nodeIdMap) {
        return new RuntimeTimerNode {
            Delay = MainMenuGraph.ResolvePortValue<float>(GetInputPortByName("Delay")),
            OnFinishNodeId = MainMenuGraph.GetOutputNodeId(this, "out", nodeIdMap),
        };
    }
}
