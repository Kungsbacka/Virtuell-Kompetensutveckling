using System;

namespace VKU.BeatEngine.Shared {

    [Serializable]
    public class QueueItem {
        public QueueItemType executableType;
        public BeatExecutable beatExecutable;
        public float enqueuedAt;
    }

    public enum QueueItemType {
        Rule,
        Event,
        Bark,
    }
}
