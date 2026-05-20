using System;
using System.Collections.Generic;
using Unity.GraphToolkit.Editor;
using UnityEngine;
using UnityEngine.UI;

interface IDrawableNode {
    RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap);
}

[Serializable]
public class ButtonGroupNode : ContextNode, IDrawableNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort<float>("Spacing").WithDefaultValue(10f).Build();
        context.AddOutputPort<ILayoutConnector>("Layout").Build();
    }

    public RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap) {
        var buttons = new List<RuntimeButton>();
        for (var i = 0; i < blockCount; i++) {
            var buttonNode = GetBlock(i);
            if (buttonNode is ButtonBlock buttonBlock) {
                buttons.Add((RuntimeButton) buttonBlock.EvaluateDrawableNode(nodeIdMap));
            }
        }
        var group = new RuntimeButtonGroup {
            Buttons = buttons,
            Spacing = MainMenuGraph.ResolvePortValue<float>(GetInputPortByName("Spacing")),
        };

        return group;
    }
}

[UseWithContext(typeof(ButtonGroupNode))]
[Serializable]
public class ButtonBlock : BlockNode, IDrawableNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddInputPort<string>("ButtonText").Build();
        context.AddInputPort<Button>("ButtonPrefab").Build();
        context.AddOutputPort("out").WithDisplayName("On click").Build();
    }

    public RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap) {
        return new RuntimeButton {
            Text = MainMenuGraph.ResolvePortValue<string>(GetInputPortByName("ButtonText")),
            OnClickNodeId = MainMenuGraph.GetOutputNodeId(this, "out", nodeIdMap),
            ButtonPrefab = MainMenuGraph.ResolvePortValue<Button>(GetInputPortByName("ButtonPrefab")),
        };
    }
}

[Serializable]
public class TextNode : Node, IDrawableNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddOutputPort<ILayoutConnector>("Layout").Build();
        context.AddInputPort<bool>("Bold").Build();
        context.AddInputPort<float>("FontSize").WithDefaultValue(16f).Build();
        context.AddInputPort<string>("Text").Build();
    }

    public RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap) {
        return new RuntimeText {
            Text = MainMenuGraph.ResolvePortValue<string>(GetInputPortByName("Text")),
            Bold = MainMenuGraph.ResolvePortValue<bool>(GetInputPortByName("Bold")),
            FontSize = MainMenuGraph.ResolvePortValue<float>(GetInputPortByName("FontSize")),
        };
    }
}

[Serializable]
public class ImageNode : Node, IDrawableNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddOutputPort<ILayoutConnector>("Layout").Build();
        context.AddInputPort<Sprite>("Sprite").Build();
        context.AddInputPort<int>("Width").WithDefaultValue(150).Build();
        context.AddInputPort<int>("Height").WithDefaultValue(150).Build();
    }

    public RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap) {
        return new RuntimeImage {
            Sprite = MainMenuGraph.ResolvePortValue<Sprite>(GetInputPortByName("Sprite")),
            Width = MainMenuGraph.ResolvePortValue<int>(GetInputPortByName("Width")),
            Height = MainMenuGraph.ResolvePortValue<int>(GetInputPortByName("Height")),
        };
    }
}

[Serializable]
public class AnimatedImageNode : Node, IDrawableNode {
    const string spriteCountId = "spriteCount";

    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddOutputPort<ILayoutConnector>("Layout").Build();
        context.AddInputPort<int>("Width").WithDefaultValue(150).Build();
        context.AddInputPort<int>("Height").WithDefaultValue(150).Build();

        var spriteCountOption = GetNodeOptionByName(spriteCountId);
        spriteCountOption.TryGetValue(out int spriteCount);
        for (int i = 0; i < spriteCount; i++) {
            context.AddInputPort<Sprite>($"Sprite {i}").WithDisplayName($"Bild {i + 1}").Build();
            if (i < spriteCount - 1) {
                context.AddInputPort<float>($"Pause {i}").WithDisplayName($"Paus (s)").WithDefaultValue(1f).Build();
            }
        }
    }

    protected override void OnDefineOptions(IOptionDefinitionContext context) {
        context.AddOption<int>(spriteCountId)
            .WithDefaultValue(2)
            .Delayed()
            .Build();
    }

    public RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap) {
        var frames = new List<RuntimeAnimatedImage.FrameInfo>();

        var spriteCountOption = GetNodeOptionByName(spriteCountId);
        spriteCountOption.TryGetValue(out int spriteCount);
        for (int i = 0; i < spriteCount; i++) {
            var extractDuration = i < spriteCount - 1;
            frames.Add(new RuntimeAnimatedImage.FrameInfo {
                Sprite = MainMenuGraph.ResolvePortValue<Sprite>(GetInputPortByName($"Sprite {i}")),
                Duration = extractDuration ? MainMenuGraph.ResolvePortValue<float>(GetInputPortByName($"Pause {i}")) : 0f,
            });
        }

        return new RuntimeAnimatedImage {
            Frames = frames.ToArray(),
            Width = MainMenuGraph.ResolvePortValue<int>(GetInputPortByName("Width")),
            Height = MainMenuGraph.ResolvePortValue<int>(GetInputPortByName("Height")),
        };
    }
}

[Serializable]
public class VuMeterNode : Node, IDrawableNode {
    protected override void OnDefinePorts(IPortDefinitionContext context) {
        context.AddOutputPort<ILayoutConnector>("Layout").Build();
        context.AddInputPort<VuMeter>("VuMeterPrefab").Build();
        context.AddInputPort<int>("Width").WithDefaultValue(150).Build();
        context.AddInputPort<int>("Height").WithDefaultValue(600).Build();
    }

    public RuntimeDrawable EvaluateDrawableNode(Dictionary<INode, string> nodeIdMap) {
        return new RuntimeVuMeter {
            VuMeterPrefab = MainMenuGraph.ResolvePortValue<VuMeter>(GetInputPortByName("VuMeterPrefab")),
            Width = MainMenuGraph.ResolvePortValue<int>(GetInputPortByName("Width")),
            Height = MainMenuGraph.ResolvePortValue<int>(GetInputPortByName("Height")),
        };
    }
}
