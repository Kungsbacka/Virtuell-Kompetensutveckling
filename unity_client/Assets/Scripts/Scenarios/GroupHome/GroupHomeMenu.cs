using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GroupHomeMenu : ScenarioMenu {

    [Header("Buttons")]
    [SerializeField] private Button firstPageBackButton;
    [SerializeField] private Button startLessonButton;
    [SerializeField] private Button restartScenarioButton;
    [SerializeField] private Button backToLobbyButton;

    [Header("Voice")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip instructionAudioClip;

    private bool hasStartedAudio = false;

    protected override void Awake() {
        if (audioSource == null) {
            TryGetComponent(out audioSource);
        }
        if (audioSource != null && instructionAudioClip != null) {
            audioSource.clip = instructionAudioClip;
        }

        base.Awake();
    }

    public void ShowFirstPage() {
        SetActivePage(Page.First);
    }

    public void ShowFeedbackPage() {
        SetActivePage(Page.Feedback);
    }

    protected override void SetActivePage(Page page) {
        base.SetActivePage(page);

        if (audioSource != null && instructionAudioClip != null) {
            if (page == Page.First) {
                if (!audioSource.isPlaying) {
                    if (hasStartedAudio) {
                        audioSource.UnPause();
                    } else {
                        hasStartedAudio = true;
                        audioSource.Play();
                    }
                }
            } else {
                audioSource.Pause();
            }
        }
    }

    protected override void ConfigureButtonMappings() {
        base.ConfigureButtonMappings();
        AddSingleListener(firstPageBackButton, GoBackToLobby);
        AddSingleListener(startLessonButton, StartScenario);
        AddSingleListener(restartScenarioButton, RestartScenario);
        AddSingleListener(backToLobbyButton, GoBackToLobby);
    }

    protected override void StartScenario() {
        if (audioSource != null && instructionAudioClip != null) {
            audioSource.Stop();
        }
        base.StartScenario();
    }
}
