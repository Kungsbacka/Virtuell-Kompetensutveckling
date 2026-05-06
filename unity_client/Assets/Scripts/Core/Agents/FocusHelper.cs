using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

class FocusHelper : MonoBehaviour {
    private AgentManager agentManager;

    void Awake() {
        agentManager = ServiceLocator.GetOrFind<AgentManager>();
    }

    public bool SetAgentFocus(string lookerName, string targetParameters, int fallbackLayer, float fallbackWeight = 0.9f, int? overrideDuration = null) {
        if (lookerName == null) {
            return false;
        }
        var looker = agentManager.GetAgent(lookerName);
        if (looker == null) {
            Debug.LogWarning($"FocusHelper.SetAgentFocus: Looker '{lookerName}' not found to set agent focus");
            return false;
        }
        TargetData targetData = GetTargetData(targetParameters);
        if (targetData == null) {
            Debug.LogWarning($"FocusHelper.SetAgentFocus: Could not get target data from parameters '{targetParameters}'");
            return false;
        }

        targetData.duration = overrideDuration ?? targetData.duration ?? float.MaxValue;
        if (!targetData.layer.HasValue) targetData.layer = fallbackLayer;
        if (!targetData.weight.HasValue) targetData.weight = fallbackWeight;

        return SetAgentFocus(lookerName, targetData);
    }

    public bool SetAgentFocus(string lookerName, TargetData targetData) {
        if (lookerName == null) {
            return false;
        }
        var looker = agentManager.GetAgent(lookerName);
        if (looker == null) {
            Debug.LogWarning($"FocusHelper.SetAgentFocus: Looker '{lookerName}' not found to set agent focus");
            return false;
        }
        if (targetData == null || targetData.layer == null || targetData.weight == null) {
            Debug.LogWarning($"FocusHelper.SetAgentFocus: Could not get target data from target data '{targetData}'");
            return false;
        }

        looker.SetFocus(targetData.target, targetData.layer.Value, targetData.duration.Value, targetData.weight.Value);
        return true;
    }

    public TargetData GetTargetData(string targetParameters) {
        string targetName = null;
        float? duration = null;
        int? layer = null;
        float? weight = null;
        if (!string.IsNullOrEmpty(targetParameters)) {
            var parts = targetParameters.Split(';').Select(p => p.Trim());
            targetName = parts.ElementAt(0);
            for (int i = 1; i < parts.Count(); i++) {
                var part = parts.ElementAt(i).ToLower();
                if (part.StartsWith("duration:")) {
                    duration = float.Parse(part["duration:".Length..].Trim());
                } else if (part.StartsWith("layer:")) {
                    layer = int.Parse(part["layer:".Length..].Trim());
                } else if (part.StartsWith("weight:")) {
                    weight = float.Parse(part["weight:".Length..].Trim());
                }
            }
        }

        var targetData = new TargetData {
            duration = duration,
            layer = layer,
            weight = weight
        };
        if (string.IsNullOrWhiteSpace(targetName) || string.Equals(targetName, "null", StringComparison.OrdinalIgnoreCase)) {
            // target "null" is a valid target (reset focus)
            targetData.target = null;
            return targetData;
        } else if (string.Equals(targetName, "Camera", StringComparison.OrdinalIgnoreCase)) {
            targetData.target = CameraProvider.Camera.gameObject;
            return targetData;
        }
        var agent = agentManager.GetAgent(targetName);
        if (agent != null) {
            targetData.target = agent.gameObject;
            return targetData;
        }

        // Fallback. Not an agent, search all game objects
        var gameObject = GameObject.Find(targetName);
        if (gameObject != null) {
            targetData.target = gameObject;
            return targetData;
        }

        return null;
    }

    public class TargetData {
        public GameObject target;
        public float? duration;
        public float? weight;
        public int? layer;
    }

    private class DefaultFocusEntry {
        public Guid id;
        public GameObject focusObject;
    }
}