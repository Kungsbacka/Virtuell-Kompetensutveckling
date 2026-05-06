using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class BeatEngineSettings {
        public float barkIntervalMin;
        public float barkIntervalMax;
        public float presenceDistance;
        public float eyeContactAngle;
        public float maxQueueAge;
        public List<float> starRatingThresholds;
        public List<string> initialArousalValues;
        public int firstBeat;

        internal void ClearNonSerializedFields() {
        }
    }
}
