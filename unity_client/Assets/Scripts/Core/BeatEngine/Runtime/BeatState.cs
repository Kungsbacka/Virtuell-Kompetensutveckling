using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VKU.BeatEngine.Shared;

namespace VKU.BeatEngine {
    internal class BeatState {
        private ScenarioData scenarioData;
        private bool isUserTalking = false;
        private TickEventType tickEventType = null;
        private WordCountData wordCountData = null;
        private bool isBarkTimerEnabled = true;
        private int isPlayingBeatExecutableCounter = 0;
        private bool isPlayingBarkGroup = false;
        private int currentBeat = 0;
        private float beatTimer = 0;
        private float barkTimer = 0;
        private float npcIdleTimer = 0;
        private List<BeatRule> currentRules = new();
        private List<BeatEvent> currentEvents = new();
        private List<BarkGroup> currentBarkGroups = new();
        private HashSet<string> broadcastHistory = new();

        public event Action<int> OnBeatChanged;
        public event Action<int> OnBeatUnload;

        public bool IsUserTalking => isUserTalking;
        public TickEventType TickEventType => tickEventType;
        public WordCountData WordCountData => wordCountData;
        public bool IsBarkTimerEnabled => isBarkTimerEnabled;
        public bool IsNpcIdle => isPlayingBeatExecutableCounter <= 0 && !isPlayingBarkGroup;
        public int CurrentBeat => currentBeat;
        public float BeatTimer => beatTimer;
        public float BarkTimer => barkTimer;
        public float NpcIdleTimer => npcIdleTimer;
        public List<BeatEvent> CurrentEvents => currentEvents;
        public List<BeatRule> CurrentRules => currentRules;
        public List<BarkGroup> CurrentBarkGroups => currentBarkGroups;
        public HashSet<string> BroadcastHistory => broadcastHistory;

        public void SetScenarioData(ScenarioData scenarioData) {
            this.scenarioData = scenarioData;
        }

        public void UpdateBeatTimer(float deltaTime) {
            beatTimer += deltaTime;
            if (IsNpcIdle) {
                npcIdleTimer += deltaTime;
            }
        }

        public void UpdateBarkTimer(float deltaTime) {
            if (isBarkTimerEnabled) {
                barkTimer += deltaTime;
            }
        }

        public void ResetBarkTimer() {
            barkTimer = 0;
        }

        public void SetIsUserTalking(bool isUserTalking) {
            this.isUserTalking = isUserTalking;
        }

        public void SetTickEventType(TickEventType tickEventType) {
            if (this.tickEventType != null && this.tickEventType.TryGetBroadcastName(out var previousBroadcast)) {
                // Add the previous broadcast to the history
                broadcastHistory.Add(previousBroadcast);
            }
            this.tickEventType = tickEventType;
        }

        public void SetWordCountData(WordCountData wordCountData) {
            this.wordCountData = wordCountData;
        }

        public void SetIsBarkTimerEnabled(bool isBarkTimerEnabled) {
            this.isBarkTimerEnabled = isBarkTimerEnabled;
        }

        public void IncreaseExecutableCounter() {
            isPlayingBeatExecutableCounter++;
        }

        public void DecreaseExecutableCounter() {
            isPlayingBeatExecutableCounter--;
        }

        public void SetIsPlayingBarkGroup(bool isPlayingBarkGroup) {
            this.isPlayingBarkGroup = isPlayingBarkGroup;
        }

        public void SetBeat(int beat) {
            if (currentBeat == beat) {
                return;
            }
            if (currentBeat > 0) {
                OnBeatUnload?.Invoke(currentBeat);
            }
            beatTimer = 0;
            barkTimer = 0;
            currentRules = scenarioData.rules.Where(rule => rule.beat == beat || rule.beat == 0).ToList();
            currentEvents = scenarioData.events.Where(e => e.beat == beat || e.beat == 0).ToList();
            currentBarkGroups = scenarioData.barkGroups.Where(barkGroup => barkGroup.beat == beat).ToList();
            currentBeat = beat;
            OnBeatChanged?.Invoke(currentBeat);
        }
    }

    internal abstract class TickEventType {
        private protected string eventName;

        private TickEventType(string eventName) {
            this.eventName = eventName;
        }

        public static readonly TickEventType OnBeatStart = new OnBeatStartType();
        public static readonly TickEventType OnBeatEnd = new OnBeatEndType();
        public static readonly TickEventType OnIdleTick = new OnIdleTickType();
        public static readonly TickEventType OnNoMatchingRule = new OnNoMatchingRuleType();
        public static readonly TickEventType OnAggressiveVoice = new OnAggressiveVoiceType();
        public static readonly TickEventType OnWhisper = new OnWhisperType();

        public static TickEventType OnBroadcast(string broadcastName) {
            return new OnBroadcastType(broadcastName);
        }

        public static TickEventType OnSpeechPresence(string presenceZone) {
            return new OnSpeechPresenceType(presenceZone);
        }

        public static TickEventType OnSpeechEyeContact(string eyeContact) {
            return new OnSpeechEyeContactType(eyeContact);
        }

        public override string ToString() {
            return eventName;
        }

        private sealed class OnBeatStartType : TickEventType {
            public OnBeatStartType() : base("OnBeatStart") { }
        }
        private sealed class OnBeatEndType : TickEventType {
            public OnBeatEndType() : base("OnBeatEnd") { }
        }
        private sealed class OnIdleTickType : TickEventType {
            public OnIdleTickType() : base("OnIdleTick") { }
        }
        private sealed class OnNoMatchingRuleType : TickEventType {
            public OnNoMatchingRuleType() : base("OnNoMatchingRule") { }
        }
        private sealed class OnAggressiveVoiceType : TickEventType {
            public OnAggressiveVoiceType() : base("OnAggressiveVoice") { }
        }
        private sealed class OnWhisperType : TickEventType {
            public OnWhisperType() : base("OnWhisper") { }
        }

        private sealed class OnBroadcastType : TickEventType {
            public string BroadcastName { get; }

            public OnBroadcastType(string broadcastName) : base($"Broadcast:{broadcastName}") {
                BroadcastName = broadcastName;
            }
        }

        private sealed class OnSpeechPresenceType : TickEventType {
            public string PresenceZone { get; }

            public OnSpeechPresenceType(string presenceZone) : base($"OnSpeechPresence:{presenceZone}") {
                PresenceZone = presenceZone;
            }
        }

        private sealed class OnSpeechEyeContactType : TickEventType {
            public string EyeContact { get; }

            public OnSpeechEyeContactType(string eyeContact) : base($"OnSpeechEyeContact:{eyeContact}") {
                EyeContact = eyeContact;
            }
        }

        public bool TryGetBroadcastName(out string broadcastName) {
            if (this is OnBroadcastType onBroadcast) {
                broadcastName = onBroadcast.BroadcastName;
                return true;
            }
            broadcastName = null;
            return false;
        }
    }

    internal class WordCountData {
        public int WordCount { get; set; }
        public float WordsPerSecond { get; set; }
    }
}