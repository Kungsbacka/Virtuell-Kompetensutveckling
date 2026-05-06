using System;
using VKU.BeatEngine.Shared;

/// <summary>
/// Request status for voice processing
/// </summary>
public enum RequestStatus {
    Recording,
    Pending,
    Discarded,
    Completed
}

/// <summary>
/// Snapshot of presence data captured for a session.
/// </summary>
[Serializable]
public class VoicePresenceSnapshot {
    public PresenceZoneData[] PresenceData { get; set; }
    public string[] PresenceZones { get; set; }
    public DateTime CapturedAt { get; set; }
}

/// <summary>
/// Contains all data from a voice recording session
/// </summary>
[Serializable]
public class VoiceSessionData {
    public string SessionId { get; set; }
    public DateTime RecordStartTime { get; set; }
    public DateTime RecordEndTime { get; set; }
    public float HangoverTime { get; set; }
    public bool IsAggressive { get; set; }
    public bool IsWhisper { get; set; }
    public string Transcription { get; set; }
    public string Intent { get; set; }
    public string[] NamesInTranscription { get; set; }
    public VoicePresenceSnapshot PresenceSnapshot { get; set; }

    // Request status information
    public RequestStatus Status { get; set; }
    public DateTime RequestEndTime { get; set; }

    public VoiceSessionData(string sessionId, DateTime startTime) {
        SessionId = sessionId;
        RecordStartTime = startTime;
        RecordEndTime = DateTime.MinValue;
        IsAggressive = false;
        IsWhisper = false;
        Status = RequestStatus.Recording;
        RequestEndTime = DateTime.MinValue;
    }

    public float Duration => (float) (RecordEndTime - RecordStartTime).TotalSeconds;
    public float ActiveDuration => (float) Duration - HangoverTime;
    public float RequestDuration => (float) (RequestEndTime - RecordEndTime).TotalSeconds;
    public bool HasEnded => RecordEndTime != DateTime.MinValue;
    public bool HasRequestEnded => RequestEndTime != DateTime.MinValue;
    public bool HasPresenceSnapshot => PresenceSnapshot != null;

    // Convenience properties for status checking
    public bool IsRecording => Status == RequestStatus.Recording;
    public bool IsPending => Status == RequestStatus.Pending;
    public bool IsCompleted => Status == RequestStatus.Completed || Status == RequestStatus.Discarded;
}
