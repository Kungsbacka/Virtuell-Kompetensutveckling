using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using VKU.BeatEngine.Shared;

namespace VKU.BeatEngine.Editor {

    [CustomEditor(typeof(ScenarioData))]
    public class ScenarioDataEditor : UnityEditor.Editor {
        private const string SequenceBoundaryToken = "SequenceBoundary";

        public override void OnInspectorGUI() {
            // Draw default inspector (so we see the CSV field and list)
            DrawDefaultInspector();

            ScenarioData data = (ScenarioData) target;

            Color previousButtonColor = GUI.backgroundColor;
            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("Validera importerad data (OFULLSTÄNDIG)", GUILayout.Height(25))) {
                ScenarioDataValidator.ValidateScenarioData(data);
            }
            GUI.backgroundColor = previousButtonColor;
            if (GUILayout.Button("Uppdatera regler från CSV", GUILayout.Height(25))) {
                ImportRules(data);
            }
            if (GUILayout.Button("Uppdatera barks (story) från CSV", GUILayout.Height(25))) {
                ImportBarks(data);
            }
            if (GUILayout.Button("Uppdatera actions från CSV", GUILayout.Height(25))) {
                ImportActions(data);
            }
            if (GUILayout.Button("Uppdatera events från CSV", GUILayout.Height(25))) {
                ImportEvents(data);
            }
            if (GUILayout.Button("Uppdatera intents från CSV", GUILayout.Height(25))) {
                ImportIntents(data);
            }
            if (GUILayout.Button("Uppdatera system settings från CSV", GUILayout.Height(25))) {
                ImportSystemSettings(data);
            }
            if (GUILayout.Button("Uppdatera data från alla CSV", GUILayout.Height(25))) {
                ImportRules(data);
                ImportBarks(data);
                ImportActions(data);
                ImportEvents(data);
                ImportIntents(data);
                ImportSystemSettings(data);
            }
        }

        private void ImportRules(ScenarioData data) {
            if (data.rulesCsvFile == null) {
                Debug.LogError($"Dra in en Rules CSV-fil (TextAsset) för att kunna importera.");
                data.rules.Clear();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return;
            }

            string content = data.rulesCsvFile.text;
            List<string[]> lines = ParseFullCSV(content);

            if (lines.Count < 2) return;

            data.rules.Clear();

            // Map the names instead of relying on column indexes (0, 1, 2...)
            string[] headers = lines[0];
            var map = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
                map[headers[i].Trim()] = i;

            for (int i = 1; i < lines.Count; i++) {
                string[] cols = lines[i];

                // Helper method to safely get data even if Excel columns are swapped
                string GetStringVal(string header) => map.ContainsKey(header) && map[header] < cols.Length ? cols[map[header]].Trim() : "";
                List<string> GetListVal(string header) => GetStringVal(header).Split(';').Select(val => val.Trim()).Where(val => !string.IsNullOrEmpty(val)).ToList();
                int GetIntVal(string key) => int.TryParse(GetStringVal(key), out int result) ? result : 0;

                var voiceLineId = GetStringVal("Action_VoiceLineID");
                var actionIds = ParseBeatActionIds(GetStringVal("Action_AnimationID"));
                if (!string.IsNullOrEmpty(voiceLineId)) {
                    actionIds.Insert(0, voiceLineId);
                }

                BeatRule rule = new();
                int.TryParse(GetStringVal("Beat"), out rule.beat);
                rule.intent = GetStringVal("Intent");
                rule.presence = GetStringVal("Presence");
                rule.eyeContact = GetStringVal("EyeContact");
                rule.mostRelevant = GetStringVal("MostRelevant");
                rule.lookAt = GetListVal("LookAt");
                rule.actionFeedbackPos = GetStringVal("Player_FeedbackForEvaluation_Pos");
                rule.actionFeedbackNeg = GetStringVal("Player_FeedbackForEvaluation_Neg");
                rule.additionalCondition = GetStringVal("AdditionalCondition");
                rule.beatActionIds = actionIds;
                rule.arousalChanges = GetListVal("ArousalChanges");
                rule.nextBeat = GetIntVal("NextBeat");
                rule.changeBeatBeforeAction = GetIntVal("ChangeBeatBeforeAction") == 1;

                if (!string.IsNullOrWhiteSpace(GetStringVal("Whisper"))) {
                    if (!string.IsNullOrWhiteSpace(rule.additionalCondition)) {
                        rule.additionalCondition += "&";
                    }
                    var neglectingChar = GetIntVal("Whisper") != 1 ? "!" : "";
                    rule.additionalCondition += $"{neglectingChar}Whisper";
                }

                if (!string.IsNullOrWhiteSpace(rule.intent)) {
                    data.rules.Add(rule);
                }
            }

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>Import lyckades!</color> Importerade {data.rules.Count} regler till {data.name}.");
        }

        private void ImportEvents(ScenarioData data) {
            if (data.eventsCsvFile == null) {
                Debug.LogError($"Dra in en Events CSV-fil (TextAsset) för att kunna importera.");
                data.events.Clear();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return;
            }

            string content = data.eventsCsvFile.text;
            List<string[]> lines = ParseFullCSV(content);

            if (lines.Count < 2) return;

            data.events.Clear();

            // Map the names instead of relying on column indexes (0, 1, 2...)
            string[] headers = lines[0];
            var map = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
                map[headers[i].Trim()] = i;

            for (int i = 1; i < lines.Count; i++) {
                string[] cols = lines[i];

                // Helper method to safely get data even if Excel columns are swapped
                string GetStringVal(string header) => map.ContainsKey(header) && map[header] < cols.Length ? cols[map[header]].Trim() : "";
                List<string> GetListVal(string header) => GetStringVal(header).Split(';').Select(val => StripColonWhitespaces(val.Trim())).Where(val => !string.IsNullOrEmpty(val)).ToList();
                int GetIntVal(string key) => int.TryParse(GetStringVal(key), out int result) ? result : 0;

                var voiceLineId = GetStringVal("Action_VoiceLineID");
                var actionIds = ParseBeatActionIds(GetStringVal("Action_AnimationID"));
                if (!string.IsNullOrEmpty(voiceLineId)) {
                    actionIds.Insert(0, voiceLineId);
                }

                BeatEvent beatEvent = new();
                beatEvent.eventId = GetStringVal("EventID");
                int.TryParse(GetStringVal("Beat"), out beatEvent.beat);
                int.TryParse(GetStringVal("NextBeat"), out beatEvent.nextBeat);
                int.TryParse(GetStringVal("TriggerCooldown"), out beatEvent.triggerCooldown);
                beatEvent.ignoreQueue = GetIntVal("IgnoreQueue") == 1;
                beatEvent.conditions = GetListVal("Condition");
                beatEvent.lookAt = GetListVal("LookAt");
                beatEvent.actionFeedbackPos = GetStringVal("Player_FeedbackForEvaluation_Pos");
                beatEvent.actionFeedbackNeg = GetStringVal("Player_FeedbackForEvaluation_Neg");
                beatEvent.changeBeatBeforeAction = GetIntVal("ChangeBeatBeforeAction") == 1;
                beatEvent.beatActionIds = actionIds;
                beatEvent.arousalChanges = GetListVal("ArousalChanges");
                beatEvent.skipDebugLog = GetIntVal("SkipDebugLog") == 1;

                if (!string.IsNullOrWhiteSpace(beatEvent.eventId)) {
                    data.events.Add(beatEvent);
                }
            }

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>Import lyckades!</color> Importerade {data.events.Count} events till {data.name}.");
        }

        private void ImportBarks(ScenarioData data) {
            if (data.barksCsvFile == null) {
                Debug.LogError($"Dra in en Barks CSV-fil (TextAsset) för att kunna importera.");
                data.barkGroups.Clear();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return;
            }

            string content = data.barksCsvFile.text;
            List<string[]> lines = ParseFullCSV(content);

            if (lines.Count < 2) return;

            data.barkGroups.Clear();

            // Map the names instead of relying on column indexes (0, 1, 2...)
            string[] headers = lines[0];
            var map = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
                map[headers[i].Trim()] = i;

            List<Bark> barks = new();
            for (int i = 1; i < lines.Count; i++) {
                string[] cols = lines[i];

                // Helper method to safely get data even if Excel columns are swapped
                string GetStringVal(string header) => map.ContainsKey(header) && map[header] < cols.Length ? cols[map[header]].Trim() : "";
                List<string> GetListVal(string header) => GetStringVal(header).Split(';').Select(val => val.Trim()).Where(val => !string.IsNullOrEmpty(val)).ToList();
                int GetIntVal(string key) => int.TryParse(GetStringVal(key), out int result) ? result : 0;

                var voiceLineId = GetStringVal("Action_VoiceLineID");
                var actionIds = ParseBeatActionIds(GetStringVal("Action_AnimationID"));
                if (!string.IsNullOrEmpty(voiceLineId)) {
                    actionIds.Insert(0, voiceLineId);
                }

                Bark bark = new();
                int.TryParse(GetStringVal("Beat"), out bark.beat);
                int.TryParse(GetStringVal("GroupID"), out bark.groupId);
                int.TryParse(GetStringVal("Order"), out bark.order);
                bark.condition = GetStringVal("Condition");
                bark.lookAt = GetListVal("LookAt");
                bark.executionLimit = GetIntVal("ExecutionLimit");
                bark.beatActionIds = actionIds;

                if (bark.beat != 0) {
                    barks.Add(bark);
                }
            }

            barks.GroupBy(bark => (bark.beat, bark.groupId))
                .ToList()
                .Select(g => new BarkGroup {
                    beat = g.Key.beat,
                    groupId = g.Key.groupId,
                    executionLimit = g.Where(b => b.executionLimit > 0)
                          .Select(b => b.executionLimit)
                          .DefaultIfEmpty(int.MaxValue)
                          .Min(),
                    barks = g.OrderBy(b => b.order).ToList()
                })
                .ToList()
                .ForEach(barkGroup => data.barkGroups.Add(barkGroup));

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>Import lyckades!</color> Importerade {data.barkGroups.Count} barkgrupper till {data.name}.");
        }

        private void ImportActions(ScenarioData data) {
            if (data.actionsCsvFile == null) {
                Debug.LogError($"Dra in en Actions CSV-fil (TextAsset) för att kunna importera.");
                data.actions.Clear();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return;
            }

            string content = data.actionsCsvFile.text;
            List<string[]> lines = ParseFullCSV(content);

            if (lines.Count < 2) return;

            data.actions.Clear();

            // Map the names instead of relying on column indexes (0, 1, 2...)
            string[] headers = lines[0];
            var map = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
                map[headers[i].Trim()] = i;

            var ids = new HashSet<string>();
            for (int i = 1; i < lines.Count; i++) {
                string[] cols = lines[i];

                // Helper method to safely get data even if Excel columns are swapped
                string GetVal(string header) => map.ContainsKey(header) && map[header] < cols.Length ? cols[map[header]].Trim() : "";

                BeatAction beatAction = new() {
                    actionId = GetVal("ActionID"),
                    actionType = GetVal("ActionType"),
                    agent = GetVal("Character"),
                    resourceName = GetVal("ResourceName").Replace(".wav", ""),
                };

                if (string.IsNullOrWhiteSpace(beatAction.actionId)) {
                    continue;
                }

                if (ids.Contains(beatAction.actionId)) {
                    Debug.LogError($"BeatAction ID {beatAction.actionId} is already defined. Ignoring row {i + 1} in {data.actionsCsvFile.name}");
                    continue;
                }
                ids.Add(beatAction.actionId);

                data.actions.Add(beatAction);
            }

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>Import lyckades!</color> Importerade {data.actions.Count} actions till {data.name}.");
        }

        private void ImportIntents(ScenarioData data) {
            if (data.intentsCsvFile == null) {
                Debug.LogError($"Dra in en Intents CSV-fil (TextAsset) för att kunna importera.");
                data.intentInstructions = new();
                data.intentInstructions.intents.Clear();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return;
            }

            string content = data.intentsCsvFile.text;
            List<string[]> lines = ParseFullCSV(content);

            data.intentInstructions = new();
            data.intentInstructions.intents.Clear();
            string[] systemPromptCols = lines[1];
            data.intentInstructions.instructionsStart = systemPromptCols[0].Trim();
            data.intentInstructions.instructionsEnd = systemPromptCols[1].Trim();

            var intentNames = new HashSet<string>();
            // Intents starts on row 3
            for (int i = 3; i < lines.Count; i++) {
                string[] cols = lines[i];

                BeatIntent beatIntent = new() {
                    name = cols[0].Trim(),
                    color = cols[1].Trim(),
                    shortDescription = cols[2].Trim(),
                    description = cols[3].Trim(),
                    examples = cols[4].Trim(),
                };
                if (string.IsNullOrEmpty(beatIntent.name)) {
                    continue;
                }
                if (intentNames.Contains(beatIntent.name)) {
                    Debug.LogError($"Intent {beatIntent.name} is already defined. Ignoring row {i + 1} in {data.intentsCsvFile.name}");
                    continue;
                }
                intentNames.Add(beatIntent.name);

                data.intentInstructions.intents.Add(beatIntent);
            }

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>Import lyckades!</color> Importerade {data.intentInstructions.intents.Count} intents till {data.name}.");
        }

        private void ImportSystemSettings(ScenarioData data) {
            if (data.systemCsvFile == null) {
                Debug.LogError($"Dra in en System Settings CSV-fil (TextAsset) för att kunna importera.");
                data.beatEngineSettings = new();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return;
            }

            string content = data.systemCsvFile.text;
            List<string[]> lines = ParseFullCSV(content);

            // Create a map where the key is column 0 (Parameter) and the value is column 1 (Value)
            var configMap = lines
                .Where(r => r.Length >= 2)
                .ToDictionary(
                    r => r[0].Trim(),
                    r => r[1].Trim(),
                    StringComparer.OrdinalIgnoreCase
                );

            // Strings: Return the value or an empty string if the key is not found
            string GetStringVal(string key) => configMap.TryGetValue(key, out var val) ? val : "";

            // Lists: Handle semicolon-separated values
            List<string> GetListVal(string header) => GetStringVal(header).Split(';').Select(val => val.Trim()).Where(val => !string.IsNullOrEmpty(val)).ToList();

            // Floats: Handle both dot and comma
            float GetFloatVal(string key) => ParseFloat(GetStringVal(key));

            // Integers
            int GetIntVal(string key) => int.TryParse(GetStringVal(key), out int result) ? result : 0;

            data.beatEngineSettings = new() {
                barkIntervalMin = GetFloatVal("BarkIntervalMin"),
                barkIntervalMax = GetFloatVal("BarkIntervalMax"),
                presenceDistance = GetFloatVal("NearDistanceMeters"),
                eyeContactAngle = GetFloatVal("EyeContactAngleDeg"),
                maxQueueAge = GetFloatVal("MaxQueueAge"),
                starRatingThresholds = GetListVal("StarRatingThresholds").Select(val => ParseFloat(val)).ToList(),
                initialArousalValues = GetListVal("ArousalValues"),
                firstBeat = GetIntVal("FirstBeat"),
            };

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>Import lyckades!</color> Importerade system settings till {data.name}.");
        }

        private List<string[]> ParseFullCSV(string fullText) {
            var rows = new List<string[]>();
            var currentRow = new List<string>();
            var currentField = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < fullText.Length; i++) {
                char c = fullText[i];

                if (inQuotes) {
                    if (c == '"' && i + 1 < fullText.Length && fullText[i + 1] == '"') {
                        // Handle escaped quotes ("")
                        currentField.Append('"');
                        i++;
                    } else if (c == '"') {
                        // Quote closes
                        inQuotes = false;
                    } else {
                        // Normal text or newline inside quote
                        currentField.Append(c);
                    }
                } else {
                    if (c == '"') {
                        inQuotes = true;
                    } else if (c == ';') {
                        // New field
                        currentRow.Add(currentField.ToString());
                        currentField.Clear();
                    } else if (c == '\n' || (c == '\r' && i + 1 < fullText.Length && fullText[i + 1] == '\n')) {
                        // New line (handles both \n and \r\n)
                        if (c == '\r') i++;
                        currentRow.Add(currentField.ToString());
                        rows.Add(currentRow.ToArray());
                        currentRow.Clear();
                        currentField.Clear();
                    } else {
                        currentField.Append(c);
                    }
                }
            }

            // Add last field/row if file doesn't end with newline
            if (currentRow.Count > 0 || currentField.Length > 0) {
                currentRow.Add(currentField.ToString());
                rows.Add(currentRow.ToArray());
            }

            return rows;
        }

        private float ParseFloat(string value) {
            string val = value.Replace(',', '.');
            return float.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out float result) ? result : 0f;
        }

        private static List<string> ParseBeatActionIds(string rawValue) {
            var results = new List<string>();
            if (string.IsNullOrWhiteSpace(rawValue)) {
                return results;
            }

            var tokenBuilder = new StringBuilder();

            void FlushToken() {
                var token = tokenBuilder.ToString().Trim();
                tokenBuilder.Clear();
                if (string.IsNullOrEmpty(token)) {
                    return;
                }
                results.Add(token);
            }

            foreach (var ch in rawValue) {
                if (ch == ';') {
                    FlushToken();
                    continue;
                }

                if (ch == '>') {
                    FlushToken();
                    results.Add(SequenceBoundaryToken);
                    continue;
                }

                tokenBuilder.Append(ch);
            }

            FlushToken();
            return results;
        }

        private static string StripColonWhitespaces(string text) {
            return Regex.Replace(text, @"\s*:\s*", ":");
        }
    }
}