using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class BeatRule : BeatExecutable {
        public int beat;
        public string intent;
        public string presence;
        public string eyeContact;
        public string mostRelevant;
        public string additionalCondition;

        internal void ClearNonSerializedFields() {
        }
    }
}
