using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GroupHomeController : ScenarioController, IAudioPathResolver {

    [Header("Stress Meter")]
    [SerializeField] private GameObject stressMeterContainer;
    [SerializeField] private Image stressMeter;
    [SerializeField] private Sprite stressGreen;
    [SerializeField] private Sprite stressYellow;
    [SerializeField] private Sprite stressRed;

    [Header("Misc")]
    [SerializeField] private ButtonPromptTrigger alarmButtonPromptTrigger;
    [SerializeField] private GroupHomeClient olleAgent;

    [Header("Feedback")]
    [SerializeField] private List<string> greenFeedbackAlternatives = new();
    [SerializeField] private List<string> yellowFeedbackAlternatives = new();
    [SerializeField] private List<string> redFeedbackAlternatives = new();
    [SerializeField] private List<string> alarmPressedFeedbackAlternatives = new();

    private Sprite currentStressSprite;
    private int currentStressLevel = 0;
    private bool didPressAlarmButton = false;

    protected override void Awake() {
        base.Awake();
        InGameDebugConsole.RegisterVariable("Beat", "?");
        InGameDebugConsole.RegisterVariable("BeatTimer", "?");
        InGameDebugConsole.RegisterVariable("BarkTimer", "?");
        InGameDebugConsole.RegisterVariable("Olle", "?");
    }

    void Start() {
        if (alarmButtonPromptTrigger) {
            alarmButtonPromptTrigger.gameObject.SetActive(false);
        }
    }

    void OnEnable() {
        if (alarmButtonPromptTrigger) {
            alarmButtonPromptTrigger.OnButtonPressed += AlarmButtonPressed;
        }
        if (olleAgent != null) {
            olleAgent.OnArousalChanged += OnOlleArousalChanged;
        }
        Broadcast.Subscribe("ShowAlarmButton", OnShowAlarmButton);
        Broadcast.Subscribe("HideAlarmButton", OnHideAlarmButton);
        Broadcast.Subscribe("ShowStressMeter", OnShowStressMeter);
        Broadcast.Subscribe("HideStressMeter", OnHideStressMeter);
    }

    void OnDisable() {
        if (alarmButtonPromptTrigger) {
            alarmButtonPromptTrigger.OnButtonPressed -= AlarmButtonPressed;
        }
        if (olleAgent != null) {
            olleAgent.OnArousalChanged -= OnOlleArousalChanged;
        }
        Broadcast.Unsubscribe("ShowAlarmButton", OnShowAlarmButton);
        Broadcast.Unsubscribe("HideAlarmButton", OnHideAlarmButton);
        Broadcast.Unsubscribe("ShowStressMeter", OnShowStressMeter);
        Broadcast.Unsubscribe("HideStressMeter", OnHideStressMeter);
    }

    protected override string BuildFeedbackString() {
        var userFeedback = base.BuildFeedbackString();

        static string GetRandom(List<string> list) => list[Random.Range(0, list.Count)];

        if (didPressAlarmButton && alarmPressedFeedbackAlternatives.Count > 0) {
            userFeedback += "\n\n" + GetRandom(alarmPressedFeedbackAlternatives);
        } else if (!didPressAlarmButton) {
            if (currentStressLevel == 0 && greenFeedbackAlternatives.Count > 0) {
                userFeedback += "\n\n" + GetRandom(greenFeedbackAlternatives);
            } else if (currentStressLevel == 1 && yellowFeedbackAlternatives.Count > 0) {
                userFeedback += "\n\n" + GetRandom(yellowFeedbackAlternatives);
            } else if (currentStressLevel == 2 && redFeedbackAlternatives.Count > 0) {
                userFeedback += "\n\n" + GetRandom(redFeedbackAlternatives);
            }
        }
        return userFeedback;
    }

    private void OnOlleArousalChanged(float arousal) {
        Sprite sprite;
        if (arousal <= 33) {
            currentStressLevel = 0;
            sprite = stressGreen;
        } else if (arousal <= 66) {
            currentStressLevel = 1;
            sprite = stressYellow;
        } else {
            currentStressLevel = 2;
            sprite = stressRed;
        }
        if (sprite != currentStressSprite) {
            currentStressSprite = sprite;
            if (stressMeter != null) {
                stressMeter.sprite = sprite;
            }
        }
    }

    private void OnShowAlarmButton(string broadcastName) {
        if (alarmButtonPromptTrigger) {
            alarmButtonPromptTrigger.gameObject.SetActive(true);
        }
    }

    private void OnHideAlarmButton(string broadcastName) {
        if (alarmButtonPromptTrigger) {
            alarmButtonPromptTrigger.gameObject.SetActive(false);
        }
    }

    private void OnShowStressMeter(string broadcastName) {
        if (stressMeterContainer) {
            stressMeterContainer.gameObject.SetActive(true);
        }
    }

    private void OnHideStressMeter(string broadcastName) {
        if (stressMeterContainer) {
            stressMeterContainer.gameObject.SetActive(false);
        }
    }

    private void AlarmButtonPressed() {
        didPressAlarmButton = true;
        Broadcast.Send("AlarmButtonPressed");
    }
}
