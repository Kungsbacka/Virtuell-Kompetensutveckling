using System;
using System.Collections.Generic;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class BeatExecutable {
        public List<string> lookAt;
        public List<string> beatActionIds;
        public List<string> arousalChanges;
        public int executionLimit;
        public string actionFeedbackPos;
        public string actionFeedbackNeg;
        public int nextBeat;
        public bool changeBeatBeforeAction;
    }
}
