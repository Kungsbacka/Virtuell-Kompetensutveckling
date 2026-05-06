using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VKU.BeatEngine;
using VKU.BeatEngine.Shared;

[RequireComponent(typeof(FocusHelper))]
public class BeatController : MonoBehaviour, IBeatInterface, ISystemPromptProvider, ISpeechEvaluator {
    private const int LOOKAT_ACTION_FOCUS_LAYER = 15;
    private const int TASK_EXECUTION_FOCUS_LAYER = 12;
    private const int POST_TASK_EXECUTION_FOCUS_LAYER = 11;
    private const int DEFAULT_LOOKAT_ACTION_FOCUS_LAYER = 1;

    [SerializeField] private int defaultFocusMinDuration = 5;
    [SerializeField] private LatestIntentReceiver latestIntentReceiver;

    private BeatEngine beatEngine;
    private ScenarioController scenarioController;
    private AgentManager agentManager;
    private ActionManager actionManager;
    private VoiceSessionManager voiceSessionManager;
    private AggressionDetector aggressionDetector;
    private WhisperDetector whisperDetector;
    private OvrHelper ovrHelper;
    private FocusHelper focusHelper;
    private Dictionary<string, string> currentAsyncAnimations = new();
    private CancellationTokenSource voiceSessionCompletedCts;

    private bool shouldActivateMic = false;
    public bool IsEngineActive => beatEngine.gameObject.activeSelf;
    public bool ShouldActivateMic => shouldActivateMic && IsEngineActive;

    public event Action<int> OnBeatChangedEvent;

    void Awake() {
        beatEngine = ServiceLocator.GetOrFind<BeatEngine>();
        scenarioController = ServiceLocator.GetOrFind<ScenarioController>();
        agentManager = ServiceLocator.GetOrFind<AgentManager>();
        actionManager = ServiceLocator.GetOrFind<ActionManager>();
        voiceSessionManager = ServiceLocator.GetOrFind<VoiceSessionManager>();
        aggressionDetector = ServiceLocator.GetOrFind<AggressionDetector>();
        whisperDetector = ServiceLocator.GetOrFind<WhisperDetector>();
        ovrHelper = ServiceLocator.GetOrFind<OvrHelper>();
        focusHelper = GetComponent<FocusHelper>();

        beatEngine.RegisterBeatInterface(this);

        Broadcast.SubscribeToAll(OnBroadcastReceived);
    }

    void OnEnable() {
        voiceSessionManager.OnSessionStateChanged += OnVoiceSessionStateChanged;
        aggressionDetector.OnAggressiveVoiceDetected += OnAggressiveVoiceDetected;
        whisperDetector.OnWhisperDetected += OnWhisperDetected;
    }

    void OnDisable() {
        voiceSessionManager.OnSessionStateChanged -= OnVoiceSessionStateChanged;
        aggressionDetector.OnAggressiveVoiceDetected -= OnAggressiveVoiceDetected;
        whisperDetector.OnWhisperDetected -= OnWhisperDetected;
        CancelPendingVoiceSessionCompleted();
    }

    void OnDestroy() {
        CancelPendingVoiceSessionCompleted();
        Broadcast.UnsubscribeFromAll(OnBroadcastReceived);
    }

    public void SetEngineActive(bool active) {
        beatEngine.gameObject.SetActive(active);
    }

    private async void OnVoiceSessionStateChanged(VoiceSessionData session) {
        var isTalking = !session.IsCompleted;
        if (isTalking) {
            CancelPendingVoiceSessionCompleted();
            beatEngine.SetIsUserTalking(true);
            return;
        }

        // If user is not talking, wait 100ms to update engine state so that the voice action evaluation has time to complete
        if (voiceSessionCompletedCts != null) {
            return;
        }

        voiceSessionCompletedCts = new CancellationTokenSource();
        var token = voiceSessionCompletedCts.Token;

        try {
            await Task.Delay(100, token);
            if (!token.IsCancellationRequested) {
                beatEngine.SetIsUserTalking(false);
            }
        } catch (TaskCanceledException) {
            // Valid cancellation
        }
    }

    private void CancelPendingVoiceSessionCompleted() {
        if (voiceSessionCompletedCts == null) {
            return;
        }

        voiceSessionCompletedCts.Cancel();
        voiceSessionCompletedCts.Dispose();
        voiceSessionCompletedCts = null;
    }

    private void OnAggressiveVoiceDetected() {
        beatEngine.OnAggressiveVoice();
    }

    private void OnWhisperDetected() {
        beatEngine.OnWhisper();
    }

    private void OnBroadcastReceived(string broadcastName) {
        Debug.Log($"BeatController: Broadcast received: {broadcastName}");

        beatEngine.OnBroadcastReceived(broadcastName);
    }

    public async Task ExecuteBeatActions(IEnumerable<BeatAction> beatActions, IEnumerable<string> agentFocusTargets) {
        var tasks = new List<Task>();
        var lookers = new HashSet<string>();

        if (beatActions.Count() == 0) {
            return;
        }

        Debug.Log($"BeatController: Executing {beatActions.Count()} beat actions");

        if (agentFocusTargets != null) {
            foreach (var lookAtAgent in agentFocusTargets) {
                var parts = lookAtAgent.Split(':').Select(p => p.Trim());
                if (parts.Count() != 2) {
                    continue;
                }
                if (focusHelper.SetAgentFocus(parts.ElementAt(0), parts.ElementAt(1), fallbackLayer: TASK_EXECUTION_FOCUS_LAYER)) {
                    lookers.Add(parts.ElementAt(0));

                    // If looking at the camera; make them look a minimum amount of time.
                    if (parts.ElementAt(1).ToLowerInvariant().Contains("camera")) {
                        var targetData = focusHelper.GetTargetData(parts.ElementAt(1));
                        targetData.layer = POST_TASK_EXECUTION_FOCUS_LAYER;
                        targetData.duration = defaultFocusMinDuration;
                        targetData.weight ??= 0.5f;
                        focusHelper.SetAgentFocus(lookerName: parts.ElementAt(0), targetData);
                    }
                }
            }
        }

        foreach (var beatAction in beatActions) {
            if (beatAction.GetActionType() == BeatActionType.SequenceBoundary) {
                await Task.WhenAll(tasks);
                tasks.Clear();
                continue;
            }
            var resourceName = beatAction.GetProcessedResourceName(this);
            BaseAction action = null;
            float duration;
            Debug.Log($"BeatController: Beat action {beatAction.actionType} on agent {beatAction.agent}. Resource: {resourceName}");
            switch (beatAction.GetActionType()) {
                case BeatActionType.VoiceLine:
                    action = ActionFactory.CreateAgentAction(beatAction.agent, AgentActionType.PlayAudio, resourceName);
                    break;
                case BeatActionType.Animation:
                    await StopAsyncAnimation(beatAction.agent);
                    action = ActionFactory.CreateAgentAction(beatAction.agent, AgentActionType.PlayAnimation, resourceName);
                    break;
                case BeatActionType.AsyncAnimation:
                    await StopAsyncAnimation(beatAction.agent);
                    currentAsyncAnimations[beatAction.agent] = resourceName.Split(";").First();
                    action = ActionFactory.CreateAgentAction(beatAction.agent, AgentActionType.PlayAnimation, resourceName, awaitCompletion: false);
                    break;
                case BeatActionType.MoveToPosition:
                    await StopAsyncAnimation(beatAction.agent);
                    action = ActionFactory.CreateAgentAction(beatAction.agent, AgentActionType.MoveToPosition, resourceName);
                    break;
                case BeatActionType.Teleport:
                    if (string.Equals(beatAction.agent, "Camera", StringComparison.OrdinalIgnoreCase)) {
                        ovrHelper.MoveCameraToPosition(GameObject.Find(resourceName).transform);
                    } else {
                        await StopAsyncAnimation(beatAction.agent);
                        action = ActionFactory.CreateAgentAction(beatAction.agent, AgentActionType.Teleport, resourceName);
                    }
                    break;
                case BeatActionType.EnableTeleport:
                    ovrHelper.SetLocomotorEnabled(true);
                    break;
                case BeatActionType.DisableTeleport:
                    ovrHelper.SetLocomotorEnabled(false);
                    break;
                case BeatActionType.Disable:
                    GameObject.Find(resourceName).SetActive(false);
                    break;
                case BeatActionType.Broadcast:
                    Broadcast.Send(resourceName);
                    break;
                case BeatActionType.Timeline:
                    await StopAsyncAnimation(beatAction.agent);
                    action = ActionFactory.CreateTimelineAction(resourceName);
                    break;
                case BeatActionType.LookAt:
                    focusHelper.SetAgentFocus(beatAction.agent, resourceName, fallbackLayer: LOOKAT_ACTION_FOCUS_LAYER);
                    break;
                case BeatActionType.DefaultLookAt:
                    focusHelper.SetAgentFocus(beatAction.agent, resourceName, fallbackLayer: DEFAULT_LOOKAT_ACTION_FOCUS_LAYER);
                    break;
                case BeatActionType.Pause:
                    duration = ParseFloat(resourceName);
                    action = ActionFactory.CreatePauseAction(duration);
                    break;
                case BeatActionType.EndScenario:
                    EndScenario();
                    break;
                case BeatActionType.FadeIn:
                    duration = ParseFloat(resourceName);
                    action = ActionFactory.CreateFadeAction(fadeIn: true, duration, awaitCompletion: false);
                    break;
                case BeatActionType.FadeOut:
                    duration = ParseFloat(resourceName);
                    action = ActionFactory.CreateFadeAction(fadeIn: false, duration, awaitCompletion: false);
                    break;
                case BeatActionType.FadeInSync:
                    duration = ParseFloat(resourceName);
                    action = ActionFactory.CreateFadeAction(fadeIn: true, duration, awaitCompletion: true);
                    break;
                case BeatActionType.FadeOutSync:
                    duration = ParseFloat(resourceName);
                    action = ActionFactory.CreateFadeAction(fadeIn: false, duration, awaitCompletion: true);
                    break;
                case BeatActionType.PauseBarkTimer:
                    beatEngine.SetBarkTimerEnabled(false);
                    break;
                case BeatActionType.ResumeBarkTimer:
                    beatEngine.SetBarkTimerEnabled(true);
                    break;
                case BeatActionType.StopAllVoiceLines:
                    action = ActionFactory.CreateStopAgentSoundsAction();
                    break;
                case BeatActionType.ClearQueue:
                    beatEngine.ClearQueue();
                    break;
                case BeatActionType.StopTimelines:
                    action = ActionFactory.CreateStopTimelinesAction();
                    break;
                default:
                    Debug.LogError($"BeatController: Unknown beat action type: {beatAction.actionType}");
                    break;
            }
            if (action != null) {
                var task = actionManager.ExecuteActionImmediately(action);
                tasks.Add(task);
            }
        }

        await Task.WhenAll(tasks);

        if (lookers.Count > 0) {
            foreach (var looker in lookers) {
                focusHelper.SetAgentFocus(looker, null, fallbackLayer: TASK_EXECUTION_FOCUS_LAYER);
            }
        }
    }

    private async Task StopAsyncAnimation(string agentName) {
        if (currentAsyncAnimations.ContainsKey(agentName)) {
            var animationName = currentAsyncAnimations[agentName];
            var agent = agentManager.GetAgent(agentName);
            if (agent != null) {
                var didReturnToIdle = agent.ReturnToIdleIfPlaying(animationName);
                if (didReturnToIdle) {
                    // Short pause to ensure the transition has some time to finish
                    await Task.Delay(300);
                }
            }
            currentAsyncAnimations.Remove(agentName);
        }
    }

    private void EndScenario() {
        var beatSettings = beatEngine.GetScenarioData().beatEngineSettings;
        var stars = GetCurrentStarRating(beatSettings.starRatingThresholds);

        scenarioController.ShowSummary(stars);
    }

    private int GetCurrentStarRating(List<float> starThresholds) {
        if (agentManager == null) return 0;
        var averageArousal = GetAverageArousal();

        var index = starThresholds.FindIndex(threshold => averageArousal <= threshold);
        return starThresholds.Count - index;
    }

    public float GetAverageArousal() {
        if (agentManager == null) return 0;
        return agentManager.Agents.Where(agent => agent.IsArousalTarget).Average(agent => agent.Arousal);
    }

    public IEnumerable<string> GetArousalTargets() {
        if (agentManager == null) return Enumerable.Empty<string>();
        return agentManager.Agents.Where(agent => agent.IsArousalTarget).Select(agent => agent.AgentName);
    }

    public float ApplyArousalDelta(string agentName, float delta) {
        if (agentManager == null) return 0;
        var agent = agentManager.GetAgent(agentName);
        if (agent == null) {
            Debug.LogWarning($"BeatController: Agent '{agentName}' not found for arousal change.");
            return 0;
        }
        return agent.IncreaseArousal(delta);
    }

    public float SetArousal(string agentName, float value) {
        if (agentManager == null) return 0;
        var agent = agentManager.GetAgent(agentName);
        if (agent == null) {
            Debug.LogWarning($"BeatController: Agent '{agentName}' not found for arousal change.");
            return 0;
        }
        return agent.SetArousal(value);
    }

    public float GetArousal(string agentName) {
        if (agentManager == null) return 0;
        var agent = agentManager.GetAgent(agentName);
        if (agent == null) {
            Debug.LogWarning($"BeatController: Agent '{agentName}' not found for arousal lookup.");
            return 0;
        }
        return agent.Arousal;
    }

    public void OnBeatChanged(int beat, int clearedQueueItems) {
        shouldActivateMic = beat > 0;
        InGameDebugConsole.UpdateVariable("Beat", beat.ToString());
        var queueClearInfo = "";
        if (clearedQueueItems > 0) {
            queueClearInfo = $" (kön rensad på {clearedQueueItems} regler/events)";
        }
        scenarioController.AddDebugTimelineEvent("\n-----------------------");
        scenarioController.AddDebugTimelineEvent($"Beat ändrat till {beat}{queueClearInfo}");
        OnBeatChangedEvent?.Invoke(beat);
    }

    public void OnEventQueued(BeatEvent e) {
        if (!e.skipDebugLog) {
            InGameDebugConsole.WriteLine($"Event queued: {e.eventId}");
            scenarioController.AddDebugTimelineEvent("Event matchad och lagd i kö: " + e.eventId);
        }
    }

    public void OnRuleQueued(BeatRule rule) {
        InGameDebugConsole.WriteLine($"Rule queued: {rule.intent}");
        scenarioController.AddDebugTimelineEvent("Regel matchad och lagt i kö: " + rule.intent);
    }

    public void OnEventExecute(BeatEvent e) {
        if (!e.skipDebugLog) {
            InGameDebugConsole.WriteLine($"Event executed: {e.eventId}");
            scenarioController.AddDebugTimelineEvent("Event exekveras: " + e.eventId);
        }
    }

    public void OnRuleExecute(BeatRule rule) {
        InGameDebugConsole.WriteLine($"Rule executed: {rule.intent}");
        scenarioController.AddDebugTimelineEvent("Regel exekveras: " + rule.intent);
    }

    public void OnEventDismissed(BeatEvent e) {
        if (!e.skipDebugLog) {
            InGameDebugConsole.WriteLine($"Event removed from queue: {e.eventId}");
            scenarioController.AddDebugTimelineEvent("Event borttaget från kö: " + e.eventId);
        }
    }

    public void OnRuleDismissed(BeatRule rule) {
        InGameDebugConsole.WriteLine($"Rule removed from queue: {rule.intent}");
        scenarioController.AddDebugTimelineEvent("Regel borttagen från kö: " + rule.intent);
    }

    public void OnBeatTimerChanged(int beatTimer) {
        InGameDebugConsole.UpdateVariable("BeatTimer", beatTimer.ToString());
    }

    public void OnBarkTimerChanged(int barkTimer) {
        InGameDebugConsole.UpdateVariable("BarkTimer", barkTimer.ToString());
    }

    public void AddFeedbackToUser(string feedback, bool isPositive) {
        scenarioController.AddFeedbackToUser(feedback, isPositive);
    }

    public string GetSystemPrompt() {
        return beatEngine.GetSystemPrompt();
    }

    public void EvaluateSpeech(SpeechEvaluationData speechEvaluationData) {
        var zonesInPresence = speechEvaluationData.GetZonesInPresence(beatEngine.GetScenarioData().beatEngineSettings);
        var zonesWithEyeContact = speechEvaluationData.GetZonesWithEyeContact(beatEngine.GetScenarioData().beatEngineSettings);
        scenarioController.AddDebugTimelineEvent($"Du sa '{speechEvaluationData.Transcription}'. Intent: '{speechEvaluationData.Intent}'");
        scenarioController.AddDebugTimelineEvent($" - Presence: [{string.Join(", ", zonesInPresence)}] EyeContact: [{string.Join(", ", zonesWithEyeContact)}]");
        beatEngine.OnSpeechData(speechEvaluationData);

        // Temporary: Display the intent onscreen
        if (latestIntentReceiver != null) {
            var beatIntent = beatEngine.GetScenarioData().intentInstructions.intents.FirstOrDefault(i => string.Equals(i.name, speechEvaluationData.Intent, StringComparison.OrdinalIgnoreCase));
            if (beatIntent != null) {
                latestIntentReceiver.OnIntent(beatIntent.shortDescription ?? beatIntent.name, beatIntent.color);
            }
        }
    }

    [ContextMenu("Dante look at jazmine")]
    private void DanteLookAtJazmine() {
        _ = ExecuteBeatActions(new List<BeatAction> {
            new() {
                actionId = "Dante_LookAt_Jazmine_4s",
                actionType = BeatActionType.LookAt.ToString(),
                agent = "Dante",
                resourceName = "Jazmine;Duration:4"
            }
        }, new List<string>());
    }

    private float ParseFloat(string value) {
        var temp = value.Replace(",", ".");
        return float.TryParse(temp, NumberStyles.Any, CultureInfo.InvariantCulture, out var durationValue) ? durationValue : 0f;
    }
}
