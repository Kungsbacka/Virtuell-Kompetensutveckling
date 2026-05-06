using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class Bark : BeatExecutable {
        public int beat;
        public int groupId;
        public int order;
        public string condition;

        internal void ClearNonSerializedFields() {
        }
    }
}
