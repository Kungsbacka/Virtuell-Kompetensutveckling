using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VKU.BeatEngine.Shared {

    [CreateAssetMenu(fileName = "NewScenario", menuName = "BeatEngine/ScenarioData")]
    public class ScenarioData : ScriptableObject {
        [Header("Inställningar")]
        public TextAsset rulesCsvFile;
        public TextAsset barksCsvFile;
        public TextAsset actionsCsvFile;
        public TextAsset eventsCsvFile;
        public TextAsset intentsCsvFile;
        public TextAsset systemCsvFile;

        [Header("Data")]
        public List<BeatRule> rules = new();
        public List<BarkGroup> barkGroups = new();
        public List<BeatAction> actions = new();
        public List<BeatEvent> events = new();
        public IntentInstructions intentInstructions = new();
        public BeatEngineSettings beatEngineSettings = new();

        private Dictionary<string, BeatAction> beatActions = null;

        public List<BeatAction> GetBeatActions(IEnumerable<string> actionIds) {
            beatActions ??= actions.ToDictionary(action => action.actionId);
            if (actionIds == null) {
                return new List<BeatAction>();
            }
            return actionIds
                .Where(actionId => {
                    if (actionId == BeatActionType.SequenceBoundary.ToString()) {
                        return true;
                    }
                    var hasKey = beatActions.ContainsKey(actionId);
                    if (!hasKey) {
                        Debug.LogWarning($"ScenarioData: GetBeatActions: Action ID {actionId} not found in actions list");
                    }
                    return hasKey;
                })
                .Select(actionId => actionId == BeatActionType.SequenceBoundary.ToString()
                    ? new BeatAction { actionType = BeatActionType.SequenceBoundary.ToString() }
                    : beatActions[actionId])
                .ToList();
        }

        public BeatAction GetBeatAction(string actionId) {
            beatActions ??= actions.ToDictionary(action => action.actionId);
            return beatActions[actionId];
        }

        public void ClearNonSerializedFields() {
            rules.ForEach(rule => rule.ClearNonSerializedFields());
            barkGroups.ForEach(barkGroup => barkGroup.ClearNonSerializedFields());
            actions.ForEach(action => action.ClearNonSerializedFields());
            events.ForEach(e => e.ClearNonSerializedFields());
            intentInstructions.ClearNonSerializedFields();
            beatEngineSettings.ClearNonSerializedFields();
        }
    }
}