using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class BarkGroup {
        public int beat;
        public int groupId;
        public int executionLimit;
        public List<Bark> barks = new();

        [NonSerialized] public int playCount = 0;

        internal void ClearNonSerializedFields() {
            playCount = 0;
            barks.ForEach(bark => bark.ClearNonSerializedFields());
        }
    }
}
