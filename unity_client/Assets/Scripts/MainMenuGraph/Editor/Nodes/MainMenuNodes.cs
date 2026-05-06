using System;
using System.Collections.Generic;
using Unity.GraphToolkit.Editor;
using UnityEngine;

[Serializable]
public class StartNode : Node {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddOutputPort("out").Build();
        context.AddOutputPort("mainMenu").Build();
    }
}

[Serializable]
public class MainMenuNode : ContextNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort("in").Build();
        context.AddOutputPort("back").WithDisplayName("Bakåt").Build();

        context.AddInputPort<RuntimeActionNode>("OnLoadAction").WithDisplayName("Action on load").Build();
    }

    public List<RuntimeDrawable> GetDrawables(Dictionary<INode, string> nodeIdMap) {
        var drawables = new List<RuntimeDrawable>();

        for (var i = 0; i < blockCount; i++) {
            var blockNode = GetBlock(i);
            var layoutPort = blockNode.GetInputPortByName("Layout");
            var layoutNode = layoutPort.firstConnectedPort.GetNode();
            if (layoutNode is IDrawableNode drawableNode) {
                drawables.Add(drawableNode.EvaluateDrawableNode(nodeIdMap));
            }
        }

        return drawables;
    }
}

[UseWithContext(typeof(MainMenuNode))]
[Serializable]
public class LayoutBlock : BlockNode {
    const string buttonCounId = "buttonCount";
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort<ILayoutConnector>("Layout").Build();
    }
}

[Serializable]
public class LoadSceneNode : Node {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort("in").Build();
        context.AddInputPort<float>("FadeInDuration").WithDisplayName("Fade duration (s)").WithDefaultValue(0f).Build();
        context.AddInputPort<string>("SceneName").Build();
    }
}
