using System;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class VoiceLine {
        public string voiceLineId;
        public string agent;
        public string text;
        public string emotion;
        public string resourceName;
        public string comment;
    }
}
