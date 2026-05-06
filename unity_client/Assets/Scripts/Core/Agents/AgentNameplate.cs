using UnityEngine;

/// <summary>
/// Handles floating label for a BaseAgent.
/// </summary>
[RequireComponent(typeof(BaseAgent))]
public class AgentNameplate : FloatingLabel {

    [Header("Highlight Settings")]
    [Tooltip("If true, the nameplate will be highlighted if the agent is the most relevant agent")]
    [SerializeField] private bool hightlightIfMostRelevant = false;
    [Tooltip("The color to highlight the nameplate")]
    [SerializeField] private Color highlightColor = Color.yellow;
    [SerializeField] private float highlightScaleFactor = 1.3f;

    private AgentManager agentManager;
    private BaseAgent agent;
    private bool isMostRelevant = false;

    void Awake() {
        agent = GetComponent<BaseAgent>();
        agentManager = ServiceLocator.GetOrFind<AgentManager>();
        if (agentManager != null && hightlightIfMostRelevant) {
            agentManager.OnMostRelevantAgentChanged += OnMostRelevantAgentChanged;
        }
    }

    void OnDestroy() {
        if (agentManager != null && hightlightIfMostRelevant) {
            agentManager.OnMostRelevantAgentChanged -= OnMostRelevantAgentChanged;
        }
    }

    void Start() {
        Initialize(agent.AgentName, agent.GetHead());
    }

    protected override float GetCustomScaleFactor() {
        return isMostRelevant ? highlightScaleFactor : 1.0f;
    }

    private void OnMostRelevantAgentChanged(string agentName) {
        if (!hightlightIfMostRelevant) {
            return;
        }
        var currentIsMostRelevant = agentName == agent.AgentName;
        if (currentIsMostRelevant != isMostRelevant) {
            isMostRelevant = currentIsMostRelevant;
            if (isMostRelevant) {
                SetCustomTextColor(highlightColor);
            } else {
                SetCustomTextColor(null);
            }
        }
    }
}