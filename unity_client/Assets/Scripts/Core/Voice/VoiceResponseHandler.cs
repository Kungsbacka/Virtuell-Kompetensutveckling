using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VKU.BeatEngine.Shared;

public class VoiceResponseHandler : MonoBehaviour {

    public event Action<SpeechEvaluationData> OnSpeechData;

    private ISpeechEvaluator speechEvaluator;
    private VoiceSessionManager voiceSessionManager;
    private AgentManager agentManager;
    private readonly HashSet<string> processedSessions = new();

    private void OnEnable() {
        speechEvaluator = ServiceLocator.GetOrFind<ISpeechEvaluator>();
        voiceSessionManager = ServiceLocator.GetOrFind<VoiceSessionManager>();
        agentManager = ServiceLocator.GetOrFind<AgentManager>();

        voiceSessionManager.OnSessionStateChanged += OnSessionStateChanged;
    }

    private void OnDisable() {
        voiceSessionManager.OnSessionStateChanged -= OnSessionStateChanged;
    }

    private void OnSessionStateChanged(VoiceSessionData session) {
        if (session == null || string.IsNullOrEmpty(session.SessionId)) {
            return;
        }

        if (session.IsCompleted && !processedSessions.Contains(session.SessionId)) {
            processedSessions.Add(session.SessionId);
            ProcessIntent(session);
        }
    }

    private void ProcessIntent(VoiceSessionData session) {
        if (speechEvaluator == null) {
            Debug.LogError("VoiceResponseHandler: Cannot process intent - No SpeechEvaluator found");
            return;
        }
        var names = session.NamesInTranscription ?? Array.Empty<string>();

        // mostRelevantAgent
        string mostRelevantAgentName = null;
        if ((session.NamesInTranscription?.Length ?? 0) > 0) {
            var namesSet = new HashSet<string>(session.NamesInTranscription.Select(n => n.ToLower()));
            var sortedByRelevance = agentManager.GetAgentsSortedByRelevance();
            var firstMatching = sortedByRelevance?.FirstOrDefault(a => a != null && namesSet.Contains(a.AgentName.ToLower()));
            mostRelevantAgentName = firstMatching != null ? firstMatching.AgentName : null;
        }
        if (mostRelevantAgentName == null) {
            var mostRelevantAgent = agentManager.GetMostRelevantAgent();
            mostRelevantAgentName = mostRelevantAgent != null ? mostRelevantAgent.AgentName : null;
        }

        string intent = string.IsNullOrEmpty(session.Intent) ? Intent.Unknown : session.Intent;

        var presenceSnapshot = session.PresenceSnapshot;
        var presenceData = presenceSnapshot?.PresenceData ?? Array.Empty<PresenceZoneData>();
        var presenceZones = presenceSnapshot?.PresenceZones ?? Array.Empty<string>();

        var speechEvaluationData = new SpeechEvaluationData {
            Intent = intent,
            NamesInTranscription = names ?? Array.Empty<string>(),
            Transcription = session.Transcription ?? "",
            ActiveTalkDuration = session.ActiveDuration,
            RecordStartTime = session.RecordStartTime,
            RecordEndTime = session.RecordEndTime,
            IsVoiceAggressive = session.IsAggressive,
            IsVoiceWhisper = session.IsWhisper,
            MostRelevantObject = mostRelevantAgentName?.Trim(),
            PresenceZones = presenceZones,
            LatestPresenceData = presenceData
        };

        speechEvaluator.EvaluateSpeech(speechEvaluationData);

        OnSpeechData?.Invoke(speechEvaluationData);
    }

}
