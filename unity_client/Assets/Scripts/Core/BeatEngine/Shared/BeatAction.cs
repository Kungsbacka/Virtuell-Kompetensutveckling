using System;
using System.Collections.Generic;
using System.Linq;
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

        // Key: "matchIndex_options" -> ensures each [[tag]] in a string has its own memory
        [NonSerialized] private readonly Dictionary<string, List<char>> _shuffleBags = new();
        // Key: "matchIndex_options" -> stores the last char picked for that specific position
        [NonSerialized] private readonly Dictionary<string, char?> _lastPickedChars = new();

        public string GetProcessedResourceName(IBeatInterface beatInterface) {
            var name = resourceName;

            if (!string.IsNullOrEmpty(name) && name.Contains("[[")) {
                int matchCounter = 0;
                name = _randomRegex.Replace(name, match => {
                    string options = match.Groups[1].Value;
                    if (string.IsNullOrEmpty(options)) return "";

                    // Create a unique key for this specific placeholder instance in the string
                    string key = $"{matchCounter}_{options}";
                    matchCounter++;

                    // 1. Initialize or refill the bag if empty
                    if (!_shuffleBags.ContainsKey(key) || _shuffleBags[key].Count == 0) {
                        _shuffleBags[key] = options.ToList();
                    }

                    var bag = _shuffleBags[key];

                    // 2. Filter candidates to avoid repeating the last picked character
                    var candidates = bag.Select((val, idx) => new { val, idx }).ToList();
                    bool hasAlternatives = options.Distinct().Count() > 1;

                    if (hasAlternatives && _lastPickedChars.ContainsKey(key) && _lastPickedChars[key].HasValue) {
                        var filtered = candidates.Where(c => c.val != _lastPickedChars[key]).ToList();
                        // Only use filtered list if it's not empty (prevents deadlock if bag has only 1 char left and it's the forbidden one)
                        if (filtered.Any()) {
                            candidates = filtered;
                        }
                    }

                    // 3. Pick a random candidate
                    var choice = candidates[_random.Next(candidates.Count)];
                    char picked = choice.val;

                    // 4. Remove the picked char from the actual bag
                    // We find the first occurrence of the picked char to remove it
                    int indexInBag = bag.IndexOf(picked);
                    bag.RemoveAt(indexInBag);

                    // 5. Update memory
                    _lastPickedChars[key] = picked;

                    return picked.ToString();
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
            _shuffleBags?.Clear();
            _lastPickedChars?.Clear();
        }
    }
}
