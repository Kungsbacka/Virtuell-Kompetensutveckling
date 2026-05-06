using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Manages all agents in the scene
/// </summary>
public class AgentManager : MonoBehaviour {
    private BaseAgent[] nonDummyAgents;
    private BaseAgent[] allAgents;
    [SerializeField] private float focusDetectionAngle = 15f;
    [Tooltip("Seconds between focus detection polls (0 = every frame)")]
    [SerializeField] private float pollFrequency = 0.75f;

    private float focusUpdateTimer = 0f;

    public BaseAgent[] Agents => nonDummyAgents ?? Array.Empty<BaseAgent>();
    public BaseAgent[] AgentsIncludingDummy => allAgents ?? Array.Empty<BaseAgent>();
    public int AgentCount => nonDummyAgents?.Length ?? 0;

    private string mostRelevantAgentName = null;
    public event Action<string> OnMostRelevantAgentChanged;

    private void Awake() {
        InitializeAgents();
    }

    private void Start() {
        InGameDebugConsole.RegisterVariable("MostRelevant", "?");
    }

    private void Update() {
        focusUpdateTimer += Time.deltaTime;

        if (pollFrequency <= 0 || focusUpdateTimer >= pollFrequency) {
            UpdateAgentFocus();
            focusUpdateTimer = 0f;
        }
    }

    #region Initialization

    private void InitializeAgents() {
        allAgents = FindObjectsByType<BaseAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        nonDummyAgents = allAgents.Where(s => !s.IsDummyAgent).ToArray();

        Debug.Log($"AgentManager: Found {allAgents.Length} agents");
        foreach (var agent in allAgents) {
            Debug.Log($"  - {agent.AgentName}");
        }
    }

    #endregion

    #region Agent Management

    public BaseAgent GetAgent(string agentName) {
        if (allAgents == null || string.IsNullOrEmpty(agentName)) {
            return null;
        }
        var trimmedName = agentName.Trim();

        if (string.Equals(trimmedName, "MostRelevant", StringComparison.OrdinalIgnoreCase)) {
            return GetMostRelevantAgent();
        } else if (string.Equals(trimmedName, "Closest", StringComparison.OrdinalIgnoreCase)) {
            return GetClosestAgent();
        } else if (string.Equals(trimmedName, "Random", StringComparison.OrdinalIgnoreCase)) {
            return GetRandomAgent();
        }

        return allAgents.FirstOrDefault(s => s.AgentName.Equals(trimmedName, StringComparison.OrdinalIgnoreCase));
    }

    public BaseAgent[] GetAgentsInRange(float maxDistance) {
        if (nonDummyAgents == null) return new BaseAgent[0];

        return nonDummyAgents.Where(s => s.GetDistanceToPlayer() <= maxDistance).ToArray();
    }

    public BaseAgent[] GetAgentsInViewport() {
        if (nonDummyAgents == null) return new BaseAgent[0];

        var agentsInViewport = new List<BaseAgent>();
        var camera = CameraProvider.Camera;

        foreach (var agent in nonDummyAgents) {
            var targetPosition = agent.GetHeadPosition() ?? agent.transform.position;
            var viewportPoint = camera.WorldToViewportPoint(targetPosition);
            if (viewportPoint.z >= 0 && viewportPoint.x >= 0 && viewportPoint.x <= 1 &&
                viewportPoint.y >= 0 && viewportPoint.y <= 1) {
                agentsInViewport.Add(agent);
            }
        }

        return agentsInViewport.ToArray();
    }

    #endregion

    #region Focus Management

    private void UpdateAgentFocus() {
        if (nonDummyAgents == null) return;

        var agentsInViewport = GetAgentsInViewport();
        var agentsNotInViewport = nonDummyAgents.Except(agentsInViewport).ToArray();

        var mostRelevantAgent = GetMostRelevantAgent();
        if (mostRelevantAgent != null) {
            InGameDebugConsole.UpdateVariable("MostRelevant", mostRelevantAgent.AgentName);
            if (mostRelevantAgent.AgentName != mostRelevantAgentName) {
                mostRelevantAgentName = mostRelevantAgent.AgentName;
                OnMostRelevantAgentChanged?.Invoke(mostRelevantAgentName);
            }
        } else {
            InGameDebugConsole.UpdateVariable("MostRelevant", "?");
        }


        // Check for agents that should be focused
        foreach (var agent in agentsInViewport) {
            if (!agent.IsInViewport) {
                agent.OnBeingInViewport();
            }
        }

        foreach (var agent in agentsNotInViewport) {
            if (agent.IsInViewport) {
                agent.OnNotBeingInViewport();
            }
        }
    }

    private bool IsAgentInFocusAngle(BaseAgent agent) {
        float angle = agent.GetAngleToPlayer();
        return angle <= focusDetectionAngle;
    }

    #endregion

    #region Public API

    public bool AgentExists(string agentName) {
        if (allAgents == null) return false;

        return allAgents.Any(s => s.AgentName.Equals(agentName, StringComparison.OrdinalIgnoreCase));
    }

    public BaseAgent GetClosestAgent() {
        if (nonDummyAgents == null || nonDummyAgents.Length == 0) return null;

        return nonDummyAgents.OrderBy(s => s.GetDistanceToPlayer()).First();
    }

    public List<BaseAgent> GetAgentsSortedByRelevance() {
        if (nonDummyAgents == null || nonDummyAgents.Length == 0) return new List<BaseAgent>();

        return nonDummyAgents
            .OrderByDescending(s => s.IsInViewport)        // 1. Agents in viewport first
            .ThenBy(s => s.GetAngleToPlayer())             // 2. Agents with less angle to camera second
            .ThenBy(s => s.GetDistanceToPlayer())          // 3. Agents with less distance to camera third
            .ToList();
    }

    public BaseAgent GetMostRelevantAgent() {
        return GetAgentsSortedByRelevance().First();
    }

    public BaseAgent GetRandomAgent() {
        if (nonDummyAgents == null || nonDummyAgents.Length == 0) return null;

        return nonDummyAgents[UnityEngine.Random.Range(0, nonDummyAgents.Length)];
    }

    #endregion

    #region Agent Action Execution

    /// <summary>
    /// Execute a agent action
    /// </summary>
    public async Task ExecuteAgentAction(AgentAction action) {
        var agent = GetAgent(action.agentName);
        if (agent == null) {
            Debug.LogWarning($"Agent {action.agentName} not found for action {action.actionType}");
            return;
        }

        var actionData = ExtractActionData(action, agent);

        if (action.delay > 0) {
            await Task.Delay((int) (action.delay * 1000));
        }

        GameObject targetObject = null;

        switch (action.actionType) {
            case AgentActionType.PlayAudio:
                await agent.PlayAudio(actionData);
                break;
            case AgentActionType.PlayAnimation:
                var (animationName, crossFade) = ExtractAnimationData(actionData);
                await agent.PlayAnimation(animationName, crossFade: crossFade);
                break;
            case AgentActionType.MoveToPosition:
                if (string.Equals(actionData, "Camera", StringComparison.OrdinalIgnoreCase)) {
                    targetObject = CameraProvider.Camera.gameObject;
                } else {
                    targetObject = GameObject.Find(actionData);
                }
                if (targetObject != null) {
                    await agent.MoveToPosition(targetObject);
                } else {
                    Debug.LogWarning($"GameObject '{actionData}' not found for agent {action.agentName} to walk to");
                }
                break;
            case AgentActionType.Teleport:
                targetObject = GameObject.Find(actionData);
                if (targetObject != null) {
                    agent.Teleport(targetObject.transform);
                } else {
                    Debug.LogWarning($"GameObject '{actionData}' not found for agent {action.agentName} to teleport to");
                }
                break;
            case AgentActionType.TriggerAnimation:
                agent.TriggerAnimation(actionData);
                break;
            case AgentActionType.Wave:
                agent.TriggerAnimation("Wave");
                break;
            case AgentActionType.LookAtCamera:
                agent.LookAtCamera();
                break;
            case AgentActionType.ShutUp:
                agent.StopPlayingAudio();
                break;
        }
    }

    private (string, bool) ExtractAnimationData(string actionData) {
        var parts = actionData.Split(';');
        var animationName = parts[0];
        var crossFade = false;
        for (int i = 1; i < parts.Length; i++) {
            var part = parts[i].Trim();
            if (part.StartsWith("crossfade", true, System.Globalization.CultureInfo.InvariantCulture)) {
                crossFade = true;
                break;
            }
        }
        return (animationName, crossFade);
    }

    private string ExtractActionData(AgentAction action, BaseAgent agent) {
        var actionData = action.actionData;
        if (actionData != null && actionData.Contains("[AGENT]")) {
            actionData = actionData.Replace("[AGENT]", agent.AgentName);
        }
        return actionData;
    }

    #endregion
}
