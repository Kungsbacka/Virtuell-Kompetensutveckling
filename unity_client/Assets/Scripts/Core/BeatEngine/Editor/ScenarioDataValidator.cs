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

    public static class ScenarioDataValidator {
        private const string SequenceBoundaryToken = "SequenceBoundary";

        public static void ValidateScenarioData(ScenarioData data) {
            Debug.Log($"Startar validering av {data.name}.");

            ValidateRules(data, data.rules);
            ValidateBarks(data, data.barkGroups);
            ValidateActions(data, data.actions);
            ValidateEvents(data, data.events);
            ValidateIntents(data, data.intentInstructions);
            ValidateSystemSettings(data, data.beatEngineSettings);
        }

        private static void ValidateRules(ScenarioData data, List<BeatRule> rules) {
            for (var i = 0; i < rules.Count; i++) {
                var rule = rules[i];
                if (string.IsNullOrWhiteSpace(rule.intent)) {
                    Debug.Log($"<color=red>Regel {i} -</color> Saknar intent");
                } else if (!data.intentInstructions.intents.Any(intent => intent.name == rule.intent)) {
                    Debug.Log($"<color=red>Regel {i} -</color> Intentdefinition saknas för: '{rule.intent}'");
                }
            }

            ValidateExecutable(data, rules, "Regelark");
        }

        private static void ValidateBarks(ScenarioData data, List<BarkGroup> barkGroups) {
            foreach (var barkGroup in barkGroups) {
                ValidateExecutable(data, barkGroup.barks, "Barksark");
            }
        }

        private static void ValidateActions(ScenarioData data, List<BeatAction> actions) {
            var acceptedActionTypes = Enum
                .GetValues(typeof(BeatActionType))
                .Cast<BeatActionType>()
                .Select(e => e.ToString())
                .ToHashSet();
            foreach (var action in actions) {
                if (!acceptedActionTypes.Contains(action.actionType)) {
                    Debug.Log($"<color=red>Action {action.actionId} -</color> Ogiltlig action type: '{action.actionType}'");
                }
            }
        }

        private static void ValidateEvents(ScenarioData data, List<BeatEvent> events) {
            ValidateExecutable(data, events, "Eventark");
        }

        private static void ValidateIntents(ScenarioData data, IntentInstructions intentInstructions) {
            foreach (var intent in intentInstructions.intents) {
                if (string.IsNullOrWhiteSpace(intent.description) && string.IsNullOrWhiteSpace(intent.examples)) {
                    Debug.Log($"<color=red>Intent {intent.name}-</color> Saknar beskrivning och exempel");
                }
            }
        }

        private static void ValidateSystemSettings(ScenarioData data, BeatEngineSettings settings) {
            if (settings.barkIntervalMin <= 0 || settings.barkIntervalMax <= 0 || settings.barkIntervalMax < settings.barkIntervalMin) {
                Debug.Log($"<color=red>System settings -</color> Ogiltligt bark intervall: {settings.barkIntervalMin} - {settings.barkIntervalMax}");
            }

            foreach (var arousalChange in settings.initialArousalValues) {
                var colons = arousalChange.Count(c => c == ':');
                if (colons != 1) {
                    Debug.Log($"<color=red>System settings -</color> Felaktig arousal: '{arousalChange}'");
                }
            }

            if (settings.starRatingThresholds.Count != 5) {
                Debug.Log($"<color=red>System settings -</color> Felaktigt antal stjärnrating-trösklar: {settings.starRatingThresholds.Count}. Bör vara 5");
            }

            if (settings.maxQueueAge <= 0) {
                Debug.Log($"<color=orange>System settings -</color> Låg kötid: {settings.maxQueueAge}");
            }
        }

        private static void ValidateExecutable<T>(ScenarioData data, List<T> executables, string generalTitle) where T : BeatExecutable {
            var invalidActionIds = new HashSet<string>();

            for (var i = 0; i < executables.Count; i++) {
                var executable = executables[i];
                string title;
                if (executable is BeatRule) {
                    title = $"Regel {i}";
                } else if (executable is BeatEvent) {
                    title = $"Event {(executable as BeatEvent).eventId}";
                } else if (executable is Bark) {
                    title = $"Bark {(executable as Bark).beat}.{(executable as Bark).groupId}.{(executable as Bark).order}";
                } else {
                    title = $"{generalTitle} {i}";
                }
                foreach (var lookAt in executable.lookAt) {
                    var colons = lookAt.Count(c => c == ':');
                    if (colons != 1) {
                        Debug.Log($"<color=red>{title} -</color> Felaktig lookAt: '{lookAt}'");
                        break;
                    }
                }
                foreach (var actionId in executable.beatActionIds) {
                    if (actionId == SequenceBoundaryToken) {
                        continue;
                    }
                    if (!data.actions.Any(a => a.actionId == actionId)) {
                        invalidActionIds.Add(actionId);
                    }
                }

                if (executable.arousalChanges != null) {
                    foreach (var arousalChange in executable.arousalChanges) {
                        var colons = arousalChange.Count(c => c == ':' || c == '=');
                        if (colons != 1) {
                            Debug.Log($"<color=red>{title} -</color> Felaktig arousalChange: '{arousalChange}'");
                        }
                    }
                }
            }

            if (invalidActionIds.Count > 0) {
                Debug.Log($"<color=red>{generalTitle} - </color> Ogiltliga actions/voicelines: '{string.Join(", ", invalidActionIds)}'");
            }
        }

    }
}