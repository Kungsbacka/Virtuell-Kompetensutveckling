using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VKU.BeatEngine.Shared;

/// <summary>
/// Manages voice recording sessions and aggregates data from various sources
/// </summary>
public class VoiceSessionManager : MonoBehaviour {
    private VoiceProcessor voiceProcessor;
    private AppMicrophone microphone;
    private CameraZoneChecker cameraZoneChecker;

    public event Action<VoiceSessionData> OnSessionStateChanged;
    public event Action<VoiceIdleState> OnIdleStateChanged;
    private VoiceIdleState lastIdleState = VoiceIdleState.Idle;

    private readonly Dictionary<string, VoiceSessionData> activeSessions = new();
    private readonly List<PresenceZone> scenePresenceZones = new();

    private void OnEnable() {
        voiceProcessor = ServiceLocator.GetOrFind<VoiceProcessor>();
        microphone = ServiceLocator.GetOrFind<AppMicrophone>();
        cameraZoneChecker = ServiceLocator.GetOrFind<CameraZoneChecker>();

        voiceProcessor.OnVoiceDetected += OnVoiceDetected;
        voiceProcessor.OnVoiceDiscarded += OnVoiceDiscarded;
        voiceProcessor.OnServerRequest += OnServerRequest;
        voiceProcessor.OnServerRequestCompleted += OnServerRequestCompleted;
    }

    private void Start() {
        RefreshPresenceZones();
    }

    private void OnDisable() {
        voiceProcessor.OnVoiceDetected -= OnVoiceDetected;
        voiceProcessor.OnVoiceDiscarded -= OnVoiceDiscarded;
        voiceProcessor.OnServerRequest -= OnServerRequest;
        voiceProcessor.OnServerRequestCompleted -= OnServerRequestCompleted;
    }

    private void OnVoiceDetected(string voiceSessionId) {
        var session = new VoiceSessionData(voiceSessionId, DateTime.Now) {
            HangoverTime = microphone.HangoverTime
        };
        activeSessions[voiceSessionId] = session;

        OnSessionStateChanged?.Invoke(session);
        CheckIdleState();
        LogSessionTransition(session, "recording-started");
    }

    private void OnVoiceDiscarded(string voiceSessionId) {
        activeSessions.TryGetValue(voiceSessionId, out var sessionToDiscard);

        if (sessionToDiscard != null) {
            sessionToDiscard.Status = RequestStatus.Discarded;
            sessionToDiscard.RecordEndTime = DateTime.Now;
            CapturePresenceSnapshotIfNeeded(sessionToDiscard);
            OnSessionStateChanged?.Invoke(sessionToDiscard);
            CheckIdleState();
            LogSessionTransition(sessionToDiscard, "recording-discarded");
        }
    }

    private void OnServerRequest(string voiceSessionId) {
        activeSessions.TryGetValue(voiceSessionId, out var session);

        if (session != null) {
            session.Status = RequestStatus.Pending;
            session.RecordEndTime = DateTime.Now;
            CapturePresenceSnapshotIfNeeded(session);
            OnSessionStateChanged?.Invoke(session);
            CheckIdleState();
            LogSessionTransition(session, "request-started");
        }
    }

    private void OnServerRequestCompleted(ApiIntentData intentData, bool isAggressive, bool isWhisper) {
        if (intentData == null || string.IsNullOrEmpty(intentData.VoiceSessionId)) {
            Debug.LogWarning("VoiceSessionManager: Received empty intent data");
            return;
        }

        activeSessions.TryGetValue(intentData.VoiceSessionId, out var session);

        if (session != null) {
            session.Status = RequestStatus.Completed;
            session.RequestEndTime = DateTime.Now;
            session.IsAggressive = isAggressive;
            session.IsWhisper = isWhisper;
            session.Intent = intentData.Intent;
            session.NamesInTranscription = intentData.Names;
            session.Transcription = intentData.Transcription;
            CapturePresenceSnapshotIfNeeded(session);
            OnSessionStateChanged?.Invoke(session);

            CleanupOldSessions();
            CheckIdleState();
            LogSessionTransition(session, "request-completed");
        }
    }

    private void CleanupOldSessions() {
        var completedSessions = activeSessions.Values
            .Where(s => s.IsCompleted)
            .OrderByDescending(s => s.RequestEndTime)
            .Skip(1)    // Keep the latest
            .ToList();

        foreach (var session in completedSessions) {
            activeSessions.Remove(session.SessionId);
        }
    }

    private void CheckIdleState() {
        if (lastIdleState == VoiceIdleState.ProcessingVoice && activeSessions.Values.All(s => s.IsCompleted)) {
            lastIdleState = VoiceIdleState.Idle;
            OnIdleStateChanged?.Invoke(lastIdleState);
        } else if (lastIdleState == VoiceIdleState.Idle && activeSessions.Values.Any(s => !s.IsCompleted)) {
            lastIdleState = VoiceIdleState.ProcessingVoice;
            OnIdleStateChanged?.Invoke(lastIdleState);
        }
    }

    private void RefreshPresenceZones() {
        scenePresenceZones.Clear();
        FindObjectsByType<PresenceZone>(FindObjectsSortMode.None)
            .ToList()
            .ForEach(zone => scenePresenceZones.Add(zone));
    }

    private void CapturePresenceSnapshotIfNeeded(VoiceSessionData session) {
        if (session == null || session.PresenceSnapshot != null) {
            return;
        }

        var presenceData = new List<PresenceZoneData>();
        foreach (var zone in scenePresenceZones) {
            if (zone == null) {
                continue;
            }
            presenceData.Add(new PresenceZoneData {
                ZoneName = zone.ZoneName,
                Angle = zone.GetAngleToCamera(),
                Distance = zone.GetDistanceToCamera(),
                ExtraDistanceTolerance = zone.ExtraDistanceTolerance
            });
        }

        var presenceZones = cameraZoneChecker?.CurrentPresenceZones()
            ?.Select(zone => zone?.ZoneName)
            .Where(name => !string.IsNullOrEmpty(name))
            .ToArray()
            ?? Array.Empty<string>();

        session.PresenceSnapshot = new VoicePresenceSnapshot {
            PresenceData = presenceData.ToArray(),
            PresenceZones = presenceZones,
            CapturedAt = DateTime.Now
        };
    }

    private void LogSessionTransition(VoiceSessionData session, string transition) {
        if (session == null) {
            return;
        }
        var message = $"VoiceSessionManager: {transition} session {session.SessionId} ({session.Status})";
        Debug.Log(message);
    }

    public bool IsIdle => activeSessions.Values.All(s => s.IsCompleted);
}

public enum VoiceIdleState {
    Idle,
    ProcessingVoice
}