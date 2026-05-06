using UnityEngine;

/// <summary>
/// Represents a Focus Point with agent name, weight and duration
/// </summary>
[System.Serializable]
public class FocusData {
    [Tooltip("Name of the agent who will focus")]
    public string agentName;
    
    [Tooltip("Name of the GameObject in the scene the agent should focus at")]
    public string focusPoint;
    
    [Tooltip("Weight for the multi-aim constraint")]
    public float focusWeight;
    
    [Tooltip("How long the agent should keep focus at this point")]
    public float focusDuration;    
}