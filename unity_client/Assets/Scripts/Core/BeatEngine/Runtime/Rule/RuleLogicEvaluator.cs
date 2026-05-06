using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VKU.BeatEngine.Shared;

namespace VKU.BeatEngine {
    internal static class RuleLogicEvaluator {

        public static BeatRule FindFirstMatchingRule(IEnumerable<BeatRule> rules, BeatState beatState, SpeechEvaluationData speechEvaluationData, BeatEngineSettings settings, IBeatInterface beatInterface) {
            var inPresenceZone = speechEvaluationData.GetZonesInPresence(settings);
            var hasEyeContact = speechEvaluationData.GetZonesWithEyeContact(settings);
            var variables = ConditionEvaluators.BuildCommonNumericValues(beatInterface, beatState, speechEvaluationData);

            foreach (var rule in rules) {
                if (Matches(rule, speechEvaluationData, inPresenceZone, hasEyeContact, variables)) {
                    return rule;
                }
            }

            return null;
        }

        public static bool Matches(BeatRule rule, SpeechEvaluationData speechEvaluationData, IEnumerable<string> objectsInPresenceZone, IEnumerable<string> objectsWithEyeContact, Dictionary<string, float> variables) {
            if (!string.IsNullOrWhiteSpace(rule.intent) && !string.Equals(rule.intent, speechEvaluationData.Intent, StringComparison.OrdinalIgnoreCase)) {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(rule.mostRelevant)) {
                if (string.IsNullOrWhiteSpace(speechEvaluationData.MostRelevantObject)) {
                    return false;
                }
                var mostRelevantList = new List<string>() { speechEvaluationData.MostRelevantObject };
                if (!ConditionEvaluators.CheckLogicalTargetConditions(rule.mostRelevant, mostRelevantList)) {
                    return false;
                }
            }

            if (!ConditionEvaluators.CheckLogicalTargetConditions(rule.presence, objectsInPresenceZone)) {
                return false;
            }

            if (!ConditionEvaluators.CheckLogicalTargetConditions(rule.eyeContact, objectsWithEyeContact)) {
                return false;
            }

            if (!ConditionEvaluators.CheckLogicalNumberComparisonCondition(rule.additionalCondition, variables)) {
                return false;
            }

            return true;
        }
    }
}