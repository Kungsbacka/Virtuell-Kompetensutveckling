using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using VKU.BeatEngine.Shared;

namespace VKU.BeatEngine {
    public class BeatEngine : MonoBehaviour {

        [SerializeField] private ScenarioData scenarioData;
        private IBeatInterface beatInterface;
        private float eventCheckTimer = 0;
        private float elapsedTimeSinceIdleTick = 0;
        private float nextBarkCountdown = float.MaxValue;
        private readonly BeatState beatState = new();
        private readonly Queue<QueueItem> queuedItems = new();
        private int lastUnloadedBeatQueueClearedItems = 0;

        void Awake() {
            scenarioData.ClearNonSerializedFields();

            beatState.OnBeatChanged += OnBeatChanged;
            beatState.OnBeatUnload += OnBeatUnload;
        }

        void OnDestroy() {
            beatState.OnBeatChanged -= OnBeatChanged;
            beatState.OnBeatUnload -= OnBeatUnload;
        }

        void Start() {
            Init();
        }

        void Update() {
            // Always update beat timer
            beatState.UpdateBeatTimer(Time.deltaTime);
            beatInterface.OnBeatTimerChanged((int) beatState.BeatTimer);

            if (beatState.IsNpcIdle) {
                // Execute queued items
                var maxQueueAge = scenarioData.beatEngineSettings.maxQueueAge;
                while (queuedItems.Count > 0) {
                    var queueItem = queuedItems.Dequeue();
                    var timeSinceEnqueued = Time.time - queueItem.enqueuedAt;
                    // Execute item if not expired OR if no more items are queued
                    if (timeSinceEnqueued < maxQueueAge || queuedItems.Count == 0) {
                        if (queueItem.executableType == QueueItemType.Event) {
                            Debug.Log($"BeatEngine: Executing queued event {((BeatEvent) queueItem.beatExecutable).eventId}");
                        } else if (queueItem.executableType == QueueItemType.Rule) {
                            Debug.Log($"BeatEngine: Executing queued rule {((BeatRule) queueItem.beatExecutable).intent}");
                        } else {
                            Debug.Log($"BeatEngine: Executing queued item {queueItem.executableType}");
                        }
                        ExecuteBeatExecutable(queueItem.beatExecutable);
                        break;
                    } else {
                        if (queueItem.executableType == QueueItemType.Event) {
                            beatInterface.OnEventDismissed((BeatEvent) queueItem.beatExecutable);
                        } else if (queueItem.executableType == QueueItemType.Rule) {
                            beatInterface.OnRuleDismissed((BeatRule) queueItem.beatExecutable);
                        }
                        Debug.Log($"BeatEngine: Throwing expired queued item of type {queueItem.executableType}. Age: {timeSinceEnqueued}s");
                    }
                }
            }

            if (beatState.IsNpcIdle && !beatState.IsUserTalking) {
                beatState.UpdateBarkTimer(Time.deltaTime);
                beatInterface.OnBarkTimerChanged((int) beatState.BarkTimer);
                if (beatState.BarkTimer >= nextBarkCountdown) {
                    beatState.ResetBarkTimer();
                    SetNextBarkInterval();
                    PlayNextBarkGroup();
                }
            }

            if (beatState.IsNpcIdle) {
                elapsedTimeSinceIdleTick += Time.deltaTime;
                if (elapsedTimeSinceIdleTick >= 1) {
                    elapsedTimeSinceIdleTick -= 1;
                    beatState.SetTickEventType(TickEventType.OnIdleTick);
                    CheckForEvents();
                    beatState.SetTickEventType(null);
                }
            }

            eventCheckTimer += Time.deltaTime;
            if (eventCheckTimer >= 0.5f) {
                CheckForEvents();
            }
        }

        private void Init() {
            Debug.Log($"BeatEngine: Initializing beat engine");
            beatState.SetScenarioData(scenarioData);

            foreach (var initialArousalValue in scenarioData.beatEngineSettings.initialArousalValues) {
                var parts = initialArousalValue.Split(':');
                if (parts.Length < 2) {
                    Debug.LogWarning($"BeatEngine: Invalid initial arousal value '{initialArousalValue}'. Expected 'Agent:Value'.");
                    continue;
                }
                var agentName = parts[0].Trim();
                var value = float.Parse(parts[1].Trim());
                beatInterface.SetArousal(agentName, value);
            }

            beatState.SetBeat(scenarioData.beatEngineSettings.firstBeat);
            SetNextBarkInterval();
        }

        public void RegisterBeatInterface(IBeatInterface beatInterface) {
            this.beatInterface = beatInterface;
        }

        public void OnSpeechData(SpeechEvaluationData speechEvaluationData) {
            var matchingRule = RuleLogicEvaluator.FindFirstMatchingRule(beatState.CurrentRules, beatState, speechEvaluationData, scenarioData.beatEngineSettings, beatInterface);
            if (matchingRule != null) {
                EvaluateSpeechEvents(speechEvaluationData);

                queuedItems.Enqueue(new QueueItem {
                    executableType = QueueItemType.Rule,
                    beatExecutable = matchingRule,
                    enqueuedAt = Time.time
                });
                beatInterface.OnRuleQueued(matchingRule);
            } else {
                beatState.SetTickEventType(TickEventType.OnNoMatchingRule);
                CheckForEvents();
                beatState.SetTickEventType(null);
            }
        }

        private void EvaluateSpeechEvents(SpeechEvaluationData speechEvaluationData) {
            var presenceZones = speechEvaluationData.GetZonesInPresence(scenarioData.beatEngineSettings);
            var eyeContacts = speechEvaluationData.GetZonesWithEyeContact(scenarioData.beatEngineSettings);

            foreach (var presenceZone in presenceZones) {
                beatState.SetTickEventType(TickEventType.OnSpeechPresence(presenceZone));
                CheckForEvents();
                beatState.SetTickEventType(null);
            }

            foreach (var eyeContact in eyeContacts) {
                beatState.SetTickEventType(TickEventType.OnSpeechEyeContact(eyeContact));
                CheckForEvents();
                beatState.SetTickEventType(null);
            }

            if (speechEvaluationData.Transcription != null) {
                var wordCount = speechEvaluationData.Transcription.Split(' ').Length;
                var wordPerSecondData = new WordCountData {
                    WordCount = wordCount,
                    WordsPerSecond = wordCount / speechEvaluationData.ActiveTalkDuration
                };
                beatState.SetWordCountData(wordPerSecondData);
                CheckForEvents();
                beatState.SetWordCountData(null);
            }
        }

        public ScenarioData GetScenarioData() {
            return scenarioData;
        }

        public string GetSystemPrompt() {
            var allowedIntents = beatState.CurrentRules.Select(rule => rule.intent).ToHashSet();

            var promptBuilder = new StringBuilder();
            promptBuilder.AppendLine(scenarioData.intentInstructions.instructionsStart);

            foreach (var intent in allowedIntents) {
                var intentInstruction = scenarioData.intentInstructions.intents.FirstOrDefault(i => i.name == intent);
                if (intentInstruction == null) {
                    Debug.LogWarning($"BeatEngine: Intent instruction not found for intent '{intent}'.");
                    continue;
                }
                var description = intentInstruction.description;
                var examples = intentInstruction.examples;
                promptBuilder.Append("- **" + (intent ?? "") + "**: ");
                if (!string.IsNullOrWhiteSpace(description)) {
                    promptBuilder.Append(description);
                } else {
                    Debug.LogWarning($"BeatEngine: Intent description not found for intent '{intent}'.");
                }
                if (!string.IsNullOrWhiteSpace(examples)) {
                    promptBuilder.Append(" - Exempel: " + examples);
                }
                promptBuilder.AppendLine();
            }

            promptBuilder.AppendLine();
            promptBuilder.Append(scenarioData.intentInstructions.instructionsEnd);

            return promptBuilder.ToString();
        }

        public void SetIsUserTalking(bool isTalking) {
            beatState.SetIsUserTalking(isTalking);
        }

        public void OnAggressiveVoice() {
            beatState.SetTickEventType(TickEventType.OnAggressiveVoice);
            CheckForEvents();
            beatState.SetTickEventType(null);
        }

        public void OnWhisper() {
            beatState.SetTickEventType(TickEventType.OnWhisper);
            CheckForEvents();
            beatState.SetTickEventType(null);
        }

        public void OnBroadcastReceived(string broadcastName) {
            beatState.SetTickEventType(TickEventType.OnBroadcast(broadcastName));
            CheckForEvents();
            beatState.SetTickEventType(null);
        }

        public void SetBarkTimerEnabled(bool isEnabled) {
            beatState.SetIsBarkTimerEnabled(isEnabled);
        }

        public void ClearQueue() {
            queuedItems.Clear();
        }

        private void CheckForEvents() {
            eventCheckTimer = 0f;
            var events = EventConditionEvaluator.FindMatchingEvents(beatState.CurrentEvents, beatState, beatInterface);
            foreach (var e in events) {
                e.timeTriggered = Time.time;
                if (e.ignoreQueue) {
                    ExecuteBeatExecutable(e);
                } else {
                    queuedItems.Enqueue(new QueueItem {
                        executableType = QueueItemType.Event,
                        beatExecutable = e,
                        enqueuedAt = Time.time
                    });
                    beatInterface.OnEventQueued(e);
                }
            }
        }

        private void OnBeatUnload(int beat) {
            Debug.Log($"BeatEngine: Beat unloading {beat}");
            lastUnloadedBeatQueueClearedItems = queuedItems.Count;
            queuedItems.Clear();
            beatState.SetTickEventType(TickEventType.OnBeatEnd);
            CheckForEvents();
            beatState.SetTickEventType(null);
        }

        private void OnBeatChanged(int beat) {
            Debug.Log($"BeatEngine: Beat changed to {beat}");
            beatInterface.OnBeatChanged(beat, lastUnloadedBeatQueueClearedItems);
            // Events must be checked before playing bark groups
            // to ensure that events that are triggered on beat changes are executed immediately
            beatState.SetTickEventType(TickEventType.OnBeatStart);
            CheckForEvents();
            beatState.SetTickEventType(null);
            nextBarkCountdown = 0.1f;
        }

        private void SetNextBarkInterval() {
            var min = scenarioData.beatEngineSettings.barkIntervalMin;
            var max = scenarioData.beatEngineSettings.barkIntervalMax;

            nextBarkCountdown = UnityEngine.Random.Range(min, max);
        }

        private void PlayNextBarkGroup() {
            var barkGroups = beatState.CurrentBarkGroups
                .Where(barkGroup => barkGroup.playCount < barkGroup.executionLimit)
                .OrderBy(barkGroup => barkGroup.playCount).ToList();
            if (barkGroups.Count > 0) {
                PlayBarkGroup(barkGroups.First());
            }
        }

        private async void ExecuteBeatExecutable(BeatExecutable executable) {
            if (executable.GetType() == typeof(BeatEvent)) {
                beatInterface.OnEventExecute((BeatEvent) executable);
            } else if (executable.GetType() == typeof(BeatRule)) {
                beatInterface.OnRuleExecute((BeatRule) executable);
            }

            var actions = scenarioData.GetBeatActions(executable.beatActionIds);
            beatState.IncreaseExecutableCounter();
            ApplyArousalChanges(executable.arousalChanges);
            if (!string.IsNullOrWhiteSpace(executable.actionFeedbackPos)) {
                beatInterface.AddFeedbackToUser(executable.actionFeedbackPos, true);
            }
            if (!string.IsNullOrWhiteSpace(executable.actionFeedbackNeg)) {
                beatInterface.AddFeedbackToUser(executable.actionFeedbackNeg, false);
            }

            async Task DoPlayActions() => await PlayActions(actions, executable.lookAt);

            if (!executable.changeBeatBeforeAction) await DoPlayActions();
            if (executable.nextBeat != 0) {
                beatState.SetBeat(executable.nextBeat);
            }
            if (executable.changeBeatBeforeAction) await DoPlayActions();

            beatState.DecreaseExecutableCounter();
        }

        private async void PlayBarkGroup(BarkGroup barkGroup) {
            barkGroup.playCount++;
            beatState.SetIsPlayingBarkGroup(true);
            Debug.Log($"BeatEngine: Playing bark group {barkGroup.groupId} on beat {barkGroup.beat}");

            var conditionVariables = ConditionEvaluators.BuildCommonNumericValues(beatInterface, beatState);

            foreach (var bark in barkGroup.barks) {
                if (ConditionEvaluators.CheckLogicalNumberComparisonCondition(bark.condition, conditionVariables)) {
                    var actions = scenarioData.GetBeatActions(bark.beatActionIds);
                    await PlayActions(actions, bark.lookAt);
                }
            }
            beatState.SetIsPlayingBarkGroup(false);
        }

        private async Task PlayActions(IEnumerable<BeatAction> actions, IEnumerable<string> agentFocusTargets) {
            await beatInterface.ExecuteBeatActions(actions, agentFocusTargets);
        }

        private void ApplyArousalChanges(IEnumerable<string> arousalChanges) {
            if (beatInterface == null || arousalChanges == null) return;
            foreach (var change in arousalChanges) {
                if (string.IsNullOrWhiteSpace(change)) continue;
                var type = change.Contains(':') ? ":" : "=";
                var parts = change.Split(type);
                if (parts.Length < 2) {
                    Debug.LogWarning($"BeatEngine: Invalid arousal change '{change}'. Expected 'Agent:Delta'.");
                    continue;
                }
                var agentName = parts[0].Trim();
                if (string.IsNullOrEmpty(agentName)) {
                    Debug.LogWarning($"BeatEngine: Missing agent name in arousal change '{change}'.");
                    continue;
                }
                var value = parts[1].Trim().Replace(",", ".");
                if (!float.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var arousalValue)) {
                    Debug.LogWarning($"BeatEngine: Invalid arousal delta in '{change}'.");
                    continue;
                }
                if (type == ":") {
                    beatInterface.ApplyArousalDelta(agentName, arousalValue);
                } else {
                    beatInterface.SetArousal(agentName, arousalValue);
                }
            }
        }

        [ContextMenu("Test Rule 1")]
        private void TestRule1() {
            var rule = beatState.CurrentRules[0];
            queuedItems.Enqueue(new QueueItem {
                executableType = QueueItemType.Rule,
                beatExecutable = rule,
                enqueuedAt = Time.time
            });
            beatInterface.OnRuleQueued(rule);
        }

        [ContextMenu("Test Rule 3")]
        private void TestRule3() {
            var rule = beatState.CurrentRules[2];
            queuedItems.Enqueue(new QueueItem {
                executableType = QueueItemType.Rule,
                beatExecutable = rule,
                enqueuedAt = Time.time
            });
            beatInterface.OnRuleQueued(rule);
        }

        [ContextMenu("Test Table slam")]
        private void TestTableSlam() {
            queuedItems.Enqueue(new QueueItem {
                executableType = QueueItemType.Event,
                beatExecutable = new BeatEvent {
                    eventId = "TABLE_SLAM",
                    beat = 0,
                    conditions = new List<string>(),
                    beatActionIds = new List<string>() { "Dante_TableSlam" },
                    arousalChanges = new List<string>(),
                    nextBeat = 0,
                    triggerCooldown = 1000
                },
                enqueuedAt = Time.time
            });
        }

        [ContextMenu("Test Table slam twice")]
        private void TestTableSlamTwice() {
            TestTableSlam();
            TestTableSlam();
        }

        [ContextMenu("Test default focus")]
        private void TestDefaultFocus() {
            ExecuteBeatExecutable(new BeatEvent {
                eventId = "DEFAULT_FOCUS",
                beat = 0,
                conditions = new List<string>(),
                beatActionIds = new List<string>() { "MostRelevant_DefaultFocusCamera_4s" },
                arousalChanges = new List<string>(),
                nextBeat = 0,
                triggerCooldown = 1000
            });
        }

        [ContextMenu("Print System Prompt")]
        private void PrintSystemPrompt() {
            Debug.Log(GetSystemPrompt());
        }
    }
}