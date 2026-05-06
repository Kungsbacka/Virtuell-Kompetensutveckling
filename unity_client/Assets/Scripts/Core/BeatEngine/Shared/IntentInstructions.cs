using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class IntentInstructions {
        public string instructionsStart;
        public string instructionsEnd;
        public List<BeatIntent> intents = new();

        internal void ClearNonSerializedFields() {
            intents.ForEach(intent => intent.ClearNonSerializedFields());
        }
    }
}
