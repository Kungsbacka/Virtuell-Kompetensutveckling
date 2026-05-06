using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(ScenarioMenu))]
public abstract class ScenarioController : MonoBehaviour {

    [Header("Audio Paths")]
    [SerializeField] private string npcAudioBasePath = "Audio/Speech";
    [SerializeField] private string backgroundAudioBasePath = "Audio/Ambient";

    [Header("Misc")]
    [SerializeField] private List<GameObject> objectsToHideOnSummary = new();

    private BeatController beatController;
    private ScenarioMenu scenarioMenu;

    protected List<string> debugTimelineEvent = new();
    protected HashSet<string> positiveUserFeedback = new();
    protected HashSet<string> negativeUserFeedback = new();

    protected virtual void Awake() {
        scenarioMenu = GetComponent<ScenarioMenu>();
    }

    public void ResetScenario() {
        debugTimelineEvent.Clear();
        ServiceLocator.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    protected virtual string BuildFeedbackString() {
        var userFeedback = new HashSet<string>();
        foreach (var feedback in positiveUserFeedback) {
            userFeedback.Add($"+ {feedback}");
        }
        foreach (var feedback in negativeUserFeedback) {
            userFeedback.Add($"- {feedback}");
        }
        return string.Join("\n", userFeedback);
    }

    public virtual void ShowSummary(int stars) {
        TransitionToSummary(BuildFeedbackString(), stars, 1f);
    }

    public void AddFeedbackToUser(string feedback, bool isPositive) {
        if (isPositive) {
            positiveUserFeedback.Add(feedback);
        } else {
            negativeUserFeedback.Add(feedback);
        }
    }

    public void AddDebugTimelineEvent(string timelineEvent) {
        debugTimelineEvent.Add(timelineEvent);
    }

    protected virtual void TransitionToSummary(string feedback, int stars, float fadeInDuration) {
        var summaryData = new ScenarioMenu.SummaryData(feedback, stars, fadeInDuration) {
            DebugSummary = string.Join("\n", debugTimelineEvent)
        };

        foreach (var objectToHide in objectsToHideOnSummary) {
            objectToHide.SetActive(false);
        }

        scenarioMenu.ShowSummary(summaryData);
    }

    public string GetNpcClipPath(string clipName) {
        if (string.IsNullOrEmpty(clipName)) {
            return string.Empty;
        }
        return $"{npcAudioBasePath}/{clipName}";
    }

    public string GetBackgroundClipPath(string clipName) {
        if (string.IsNullOrEmpty(clipName)) {
            return string.Empty;
        }
        return $"{backgroundAudioBasePath}/{clipName}";
    }
}
