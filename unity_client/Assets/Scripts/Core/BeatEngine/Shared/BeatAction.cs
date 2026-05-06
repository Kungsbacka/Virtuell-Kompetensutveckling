using System;
using System.Text.RegularExpressions;

namespace VKU.BeatEngine.Shared {

    public enum BeatActionType {
        Unknown = 0,
        VoiceLine,
        Animation,
        AsyncAnimation,
        MoveToPosition,
        Teleport,
        EnableTeleport,
        DisableTeleport,
        Disable,
        Broadcast,
        Timeline,
        LookAt,
        DefaultLookAt,
        Pause,
        EndScenario,
        FadeOut,
        FadeIn,
        FadeOutSync,
        FadeInSync,
        PauseBarkTimer,
        ResumeBarkTimer,
        StopAllVoiceLines,
        ClearQueue,
        StopTimelines,
        SequenceBoundary,
    }

    [Serializable]
    public class BeatAction {
        public string actionId;
        public string actionType;
        public string agent;
        public string resourceName;

        [NonSerialized] private static readonly Regex _randomRegex = new(@"\[\[(.*?)\]\]", RegexOptions.Compiled);
        [NonSerialized] private static readonly Regex _arousalRegex = new(@"\[arousal:(.*?)\]", RegexOptions.Compiled);
        [NonSerialized] private static readonly Random _random = new();

        public string GetProcessedResourceName(IBeatInterface beatInterface) {
            var name = resourceName;

            if (!string.IsNullOrEmpty(name) && name.Contains("[[")) {
                name = _randomRegex.Replace(name, match => {
                    string options = match.Groups[1].Value;

                    if (options.Length == 0) return "";

                    int index = _random.Next(options.Length);
                    return options[index].ToString();
                });
            }

            // Pattern: [arousal:a|b|c]
            if (!string.IsNullOrEmpty(name) && name.Contains("[arousal:")) {
                name = _arousalRegex.Replace(name, match => {
                    string options = match.Groups[1].Value;
                    if (options.Length == 0) return "";

                    float arousal = 0f;
                    if (!string.IsNullOrWhiteSpace(agent)) {
                        arousal = beatInterface.GetArousal(agent);
                    } else {
                        arousal = beatInterface.GetAverageArousal();
                    }

                    var values = options.Split('|');

                    if (values.Length == 0) return "";

                    // Normalize arousal between 0.0 and 1.0 (assuming the scale is 0-100)
                    double percentage = Math.Max(0, Math.Min(100, arousal)) / 100.0;

                    // Calculate index
                    int index = (int) (percentage * values.Length);

                    // Handle the case where arousal is exactly 100 (which otherwise gives index == values.Length)
                    if (index >= values.Length) {
                        index = values.Length - 1;
                    }

                    return values[index];
                });
            }

            return name;
        }

        public BeatActionType GetActionType() {
            if (string.IsNullOrWhiteSpace(actionType)) {
                return BeatActionType.Unknown;
            }
            return Enum.TryParse(actionType, true, out BeatActionType parsed)
                ? parsed
                : BeatActionType.Unknown;
        }

        internal void ClearNonSerializedFields() {
        }
    }
}
