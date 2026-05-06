using System;
using System.Collections.Generic;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

[Serializable]
[Graph(AssetExtension)]
public class MainMenuGraph : Graph {

    public const string AssetExtension = "mmenugraph";

    [MenuItem("Assets/Create/Main Menu Graph", false)]
    private static void CreateMenuGraph() {
        GraphDatabase.PromptInProjectBrowserToCreateNewAsset<MainMenuGraph>();
    }

    public static T ResolvePortValue<T>(IPort port, Dictionary<INode, string> nodeIdMap = null) {
        if (port == null) {
            Debug.LogWarning("PhaseGraph.ResolvePortValue: Port is null, returning default value.");
            return default;
        }

        // Get the source port providing input to "port" (null if no connection exists)
        var sourcePort = port.firstConnectedPort;

        switch (sourcePort?.GetNode()) {
            case IConstantNode node:
                if (node != null && node.TryGetValue(out T constantValue)) {
                    return constantValue;
                }
                break;
            case IVariableNode node:
                if (node != null && node.variable != null && node.variable.TryGetDefaultValue(out T variableValue)) {
                    return variableValue;
                }
                break;
            case null:
                // If no connection exists, try to get "port" 's embedded value (returns type default if unavailable)
                if (port.TryGetValue(out T embeddedValue)) {
                    return embeddedValue;
                }
                break;
        }
        return default;
    }

    public static string GetOutputNodeId(INode node, string portName, Dictionary<INode, string> nodeIdMap) {
        if (node == null || nodeIdMap == null) {
            return null;
        }

        var port = node.GetOutputPortByName(portName);
        if (port == null || port.firstConnectedPort == null) {
            return null;
        }

        var connectedNode = port.firstConnectedPort.GetNode();
        if (connectedNode == null || !nodeIdMap.TryGetValue(connectedNode, out var mappedId)) {
            return null;
        }

        return mappedId;
    }

    public static string GetInputNodeId(INode node, string portName, Dictionary<INode, string> nodeIdMap) {
        if (node == null || nodeIdMap == null) {
            return null;
        }

        var port = node.GetInputPortByName(portName);
        if (port == null || port.firstConnectedPort == null) {
            return null;
        }

        var connectedNode = port.firstConnectedPort.GetNode();
        if (connectedNode == null || !nodeIdMap.TryGetValue(connectedNode, out var mappedId)) {
            return null;
        }

        return mappedId;
    }
}
