using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class BeatIntent {
        public string name;
        public string color;
        public string shortDescription;
        public string description;
        public string examples;

        internal void ClearNonSerializedFields() {
        }
    }
}
