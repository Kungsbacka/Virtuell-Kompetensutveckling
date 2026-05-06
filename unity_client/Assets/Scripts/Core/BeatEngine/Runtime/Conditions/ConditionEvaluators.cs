using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VKU.BeatEngine.Shared;

namespace VKU.BeatEngine {
    internal static class ConditionEvaluators {

        public static Dictionary<string, float> BuildCommonNumericValues(IBeatInterface beatInterface, BeatState beatState, SpeechEvaluationData speechEvaluationData = null) {
            var arousalTargets = beatInterface.GetArousalTargets();
            var arousalValues = arousalTargets.ToDictionary(t => t.ToLowerInvariant(), t => beatInterface.GetArousal(t));
            var variables = new Dictionary<string, float>(arousalValues) {
                { "Average".ToLowerInvariant(), beatInterface.GetAverageArousal() },
                { "IsUserTalking".ToLowerInvariant(), beatState.IsUserTalking ? 1f : 0f },
                { "IsNpcIdle".ToLowerInvariant(), beatState.IsNpcIdle ? 1f : 0f },
                { "NpcIdleTimer".ToLowerInvariant(), beatState.NpcIdleTimer },
                { "BeatTimer".ToLowerInvariant(), beatState.BeatTimer },
                { "BarkTimer".ToLowerInvariant(), beatState.BarkTimer },
                { "Beat".ToLowerInvariant(), beatState.CurrentBeat },
            };
            if (beatState.TickEventType != null) {
                variables.Add(beatState.TickEventType.ToString().ToLowerInvariant(), 1f);
            }
            foreach (var broadcast in beatState.BroadcastHistory) {
                variables.Add($"Post:{broadcast}".ToLowerInvariant(), 1f);
            }
            if (speechEvaluationData != null) {
                variables.Add("Whisper".ToLowerInvariant(), speechEvaluationData.IsVoiceWhisper ? 1f : 0f);
            }
            if (beatState.WordCountData != null) {
                variables.Add("OnWordCount".ToLowerInvariant(), beatState.WordCountData.WordCount);
                variables.Add("OnWordsPerSecond".ToLowerInvariant(), beatState.WordCountData.WordsPerSecond);
            }
            return variables;
        }

        public static bool CheckLogicalTargetConditions(string target, IEnumerable<string> actualTargets) {
            // If the target is empty, accept everything
            if (string.IsNullOrEmpty(target))
                return true;

            // Handle OR (|) - at least one part must match
            if (target.Contains("|")) {
                var parts = target.Split('|');
                return parts.Any(p => CheckLogicalTargetConditions(p.Trim(), actualTargets));
            }

            // Handle AND (&) - all parts must match
            if (target.Contains("&")) {
                var parts = target.Split('&');
                return parts.All(p => CheckLogicalTargetConditions(p.Trim(), actualTargets));
            }

            // Handle NOT (!)
            if (target.StartsWith("!")) {
                string searchTarget = target[1..].Trim();
                // Return true if actualTarget does NOT contain the named person
                return !actualTargets.Any(t => t.Equals(searchTarget, StringComparison.OrdinalIgnoreCase));
            }

            // Base case: Is the name in the list of actualTargets?
            return actualTargets.Any(t => t.Equals(target.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static bool CheckLogicalNumberComparisonCondition(string condition, Dictionary<string, float> numericValues) {
            if (string.IsNullOrWhiteSpace(condition)) {
                return true;
            }

            if (condition.Contains("|")) {
                var parts = condition.Split('|');
                return parts.Any(p => CheckLogicalNumberComparisonCondition(p.Trim(), numericValues));
            }

            if (condition.Contains("&")) {
                var parts = condition.Split('&');
                return parts.All(p => CheckLogicalNumberComparisonCondition(p.Trim(), numericValues));
            }

            if (condition.StartsWith("!")) {
                return !CheckCondition(condition[1..].Trim(), numericValues);
            }

            return CheckCondition(condition, numericValues);
        }

        private static bool CheckCondition(string condition, Dictionary<string, float> numericValues) {
            string[] operators = { ">=", "<=", "==", "=", ">", "<" };
            string op = operators.FirstOrDefault(o => condition.Contains(o, StringComparison.Ordinal));
            string finalCondition = condition.Trim();
            if (op == null) {
                // If missing operator (like "IsUserTalking" or "OnIdleTick"),
                // assume "IsUserTalking=1" or "OnIdleTick=1"
                finalCondition += "=1";
                op = "=";
            }

            int opIndex = finalCondition.IndexOf(op, StringComparison.Ordinal);
            if (opIndex <= 0 || opIndex + op.Length >= finalCondition.Length) {
                return false;
            }

            string conditionTarget = finalCondition[..opIndex].Trim().ToLowerInvariant();
            string valueText = finalCondition[(opIndex + op.Length)..].Trim();
            if (string.IsNullOrEmpty(conditionTarget) || string.IsNullOrEmpty(valueText)) {
                return false;
            }

            if (!float.TryParse(valueText.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out float targetValue)) {
                return false;
            }

            var successParse = numericValues.TryGetValue(conditionTarget, out float conditionValue);
            if (!successParse) {
                return false;
            }

            return op switch {
                ">" => conditionValue > targetValue,
                "<" => conditionValue < targetValue,
                ">=" => conditionValue >= targetValue,
                "<=" => conditionValue <= targetValue,
                "==" => Math.Abs(conditionValue - targetValue) <= 0.001f,    // Tolerance for floating point errors
                "=" => Math.Abs(conditionValue - targetValue) <= 0.001f,     // Tolerance for floating point errors
                _ => false
            };
        }
    }
}