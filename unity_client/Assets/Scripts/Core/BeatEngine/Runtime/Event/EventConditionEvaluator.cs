using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VKU.BeatEngine.Shared;

namespace VKU.BeatEngine {
    internal static class EventConditionEvaluator {

        private const float TimeTolerance = 0.05f;

        public static List<BeatEvent> FindMatchingEvents(IEnumerable<BeatEvent> events, BeatState beatState, IBeatInterface beatInterface) {
            var variables = ConditionEvaluators.BuildCommonNumericValues(beatInterface, beatState);
            var matchedEvents = new List<BeatEvent>();
            foreach (var e in events) {
                if (e.timeTriggered > 0) {
                    var timeSinceTriggered = Time.time - e.timeTriggered;
                    if (timeSinceTriggered < (e.triggerCooldown - TimeTolerance)) continue;
                }
                if (Matches(e, variables)) {
                    matchedEvents.Add(e);
                }
            }

            return matchedEvents;
        }

        public static bool Matches(BeatEvent e, Dictionary<string, float> variables) {
            return e.conditions.All(condition => {
                return ConditionEvaluators.CheckLogicalNumberComparisonCondition(condition, variables);
            });
        }
    }
}