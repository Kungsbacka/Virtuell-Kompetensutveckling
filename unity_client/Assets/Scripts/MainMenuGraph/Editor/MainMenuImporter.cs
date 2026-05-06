using System;
using System.Collections.Generic;
using System.Linq;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

[ScriptedImporter(1, MainMenuGraph.AssetExtension)]
public class MainMenuImporter : ScriptedImporter {
    public override void OnImportAsset(AssetImportContext context) {
        var editorGraph = GraphDatabase.LoadGraphForImporter<MainMenuGraph>(context.assetPath);
        var runtimeGraph = ScriptableObject.CreateInstance<RuntimeMainMenuGraph>();
        var nodeIdMap = new Dictionary<INode, string>();

        foreach (var node in editorGraph.GetNodes()) {
            nodeIdMap[node] = Guid.NewGuid().ToString();
        }

        var startNode = editorGraph.GetNodes().OfType<StartNode>().FirstOrDefault();
        if (startNode != null) {
            runtimeGraph.EntryNodeId = MainMenuGraph.GetOutputNodeId(startNode, "out", nodeIdMap);
            runtimeGraph.MainMenuNodeId = MainMenuGraph.GetOutputNodeId(startNode, "mainMenu", nodeIdMap);
        }

        foreach (var iNode in editorGraph.GetNodes()) {
            if (iNode is StartNode) {
                continue;
            }

            if (iNode is MainMenuNode mainMenuNode) {
                var runtimeNode = new RuntimeMainMenuNode {
                    NodeId = nodeIdMap[iNode]
                };
                ProcessMainMenuNode(mainMenuNode, runtimeNode, nodeIdMap);
                runtimeGraph.Nodes.Add(runtimeNode);
            } else if (iNode is IMenuActionNode menuActionNode) {
                var runtimeNode = menuActionNode.EvaluateMenuActionNode(nodeIdMap);
                runtimeNode.NodeId = nodeIdMap[iNode];
                runtimeGraph.Nodes.Add(runtimeNode);
            } else if (iNode is LoadSceneNode loadSceneNode) {
                var runtimeNode = new RuntimeLoadSceneNode {
                    NodeId = nodeIdMap[iNode]
                };
                ProcessLoadSceneNode(loadSceneNode, runtimeNode, nodeIdMap);
                runtimeGraph.Nodes.Add(runtimeNode);
            }
        }

        context.AddObjectToAsset("RuntimeData", runtimeGraph);
        context.SetMainObject(runtimeGraph);
    }

    private void ProcessMainMenuNode(MainMenuNode node, RuntimeMainMenuNode runtimeNode, Dictionary<INode, string> nodeIdMap) {
        runtimeNode.OnLoadActionNodeId = MainMenuGraph.GetInputNodeId(node, "OnLoadAction", nodeIdMap);
        runtimeNode.BackNodeId = MainMenuGraph.GetOutputNodeId(node, "back", nodeIdMap);
        node.GetDrawables(nodeIdMap).ForEach(drawable => runtimeNode.Drawables.Add(drawable));
    }

    private void ProcessLoadSceneNode(LoadSceneNode node, RuntimeLoadSceneNode runtimeNode, Dictionary<INode, string> nodeIdMap) {
        runtimeNode.SceneName = MainMenuGraph.ResolvePortValue<string>(node.GetInputPortByName("SceneName"));
        runtimeNode.FadeInDuration = MainMenuGraph.ResolvePortValue<float>(node.GetInputPortByName("FadeInDuration"));
    }
}
