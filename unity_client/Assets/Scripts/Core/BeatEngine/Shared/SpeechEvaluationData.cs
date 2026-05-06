using System;
using System.Collections.Generic;
using System.Linq;

namespace VKU.BeatEngine.Shared {
    public class SpeechEvaluationData {
        public string Intent { get; set; }
        public string[] NamesInTranscription { get; set; }
        public string Transcription { get; set; }
        public float ActiveTalkDuration { get; set; }
        public DateTime RecordStartTime { get; set; }
        public DateTime RecordEndTime { get; set; }
        public bool IsVoiceAggressive { get; set; }
        public bool IsVoiceWhisper { get; set; }
        public string MostRelevantObject { get; set; }
        public string[] PresenceZones { get; set; }
        public PresenceZoneData[] LatestPresenceData { get; set; }

        private List<string> cachedZonesInPresence = null;
        private List<string> cachedZonesWithEyeContact = null;

        public List<string> GetZonesInPresence(BeatEngineSettings settings) {
            cachedZonesInPresence ??= LatestPresenceData
                    .Where(zone => zone.Distance <= (settings.presenceDistance + zone.ExtraDistanceTolerance))
                    .Select(zone => zone.ZoneName)
                    .ToList();

            return cachedZonesInPresence;
        }

        public List<string> GetZonesWithEyeContact(BeatEngineSettings settings) {
            cachedZonesWithEyeContact ??= LatestPresenceData
                .Where(zone => zone.Angle <= settings.eyeContactAngle)
                .Select(zone => zone.ZoneName)
                .ToList();

            return cachedZonesWithEyeContact;
        }
    }
}