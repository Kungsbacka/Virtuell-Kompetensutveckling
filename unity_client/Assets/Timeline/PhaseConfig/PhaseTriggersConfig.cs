using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject configuration for phase triggers.
/// Create one asset per phase instead of creating a new class.
/// </summary>
[CreateAssetMenu(fileName = "NewPhaseTriggersConfig", menuName = "Timeline/Phase Triggers Config")]
public class PhaseTriggersConfig : ScriptableObject {

    [Tooltip("List of focus points for this phase. Index corresponds to Focus1(), Focus2(), etc.")]
    public List<FocusData> focus = new();

    public FocusData GetFocus(int index)
    {
        if( index >= 0 && index < focus.Count)
        {
            return focus[index];
        }
        return null;
    }
}