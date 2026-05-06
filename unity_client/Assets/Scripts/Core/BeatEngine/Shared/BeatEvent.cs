using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class BeatEvent : BeatExecutable {
        public string eventId;
        public int beat;
        public List<string> conditions;
        public bool skipDebugLog = false;
        public int triggerCooldown = 0;
        public bool ignoreQueue = false;

        [NonSerialized] public float timeTriggered = 0;

        internal void ClearNonSerializedFields() {
            timeTriggered = 0;
        }
    }
}
