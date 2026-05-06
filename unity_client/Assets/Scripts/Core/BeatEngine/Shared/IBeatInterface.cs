using System.Collections.Generic;
using System.Threading.Tasks;

namespace VKU.BeatEngine.Shared {
    public interface IBeatInterface {
        Task ExecuteBeatActions(IEnumerable<BeatAction> beatActions, IEnumerable<string> agentFocusTargets);
        IEnumerable<string> GetArousalTargets();
        float ApplyArousalDelta(string agentName, float delta);
        float SetArousal(string agentName, float value);
        float GetArousal(string agentName);
        float GetAverageArousal();
        void AddFeedbackToUser(string feedback, bool isPositive);
        void OnBeatChanged(int beat, int clearedQueueItems);
        void OnEventQueued(BeatEvent e);
        void OnRuleQueued(BeatRule rule);
        void OnEventExecute(BeatEvent e);
        void OnRuleExecute(BeatRule rule);
        void OnRuleDismissed(BeatRule rule);
        void OnEventDismissed(BeatEvent e);
        void OnBeatTimerChanged(int beatTimer);
        void OnBarkTimerChanged(int barkTimer);
    }
}