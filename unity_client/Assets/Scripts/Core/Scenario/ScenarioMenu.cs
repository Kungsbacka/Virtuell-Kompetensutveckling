using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public abstract class ScenarioMenu : MonoBehaviour {

    [Header("Root")]
    [SerializeField] private OVROverlayCanvas menuCanvas;

    [Header("Pages")]
    [SerializeField] private GameObject firstPage;
    [SerializeField] private GameObject secondPage;
    [SerializeField] private GameObject feedbackPage;

    [Header("Feedback")]
    [SerializeField] private ScrollRect feedbackScrollRect;
    [SerializeField] private TextMeshProUGUI feedbackTextContainer;
    [SerializeField] private Button feedbackScrollUp;
    [SerializeField] private Button feedbackScrollDown;
    [SerializeField] private Transform StarsContainer;
    [SerializeField] private Image Star;
    [SerializeField] private Image FilledStar;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 1.0f;

    private BeatController beatController;
    private OvrHelper ovrHelper;
    private SummaryData summaryData;
    private CanvasFader canvasFader;

    protected virtual void Awake() {
        beatController = ServiceLocator.GetOrFind<BeatController>();
        ovrHelper = ServiceLocator.GetOrFind<OvrHelper>();
        canvasFader = ServiceLocator.GetOrFind<CanvasFader>();

        if (beatController != null) {
            beatController.SetEngineActive(false);
        }
    }

    protected void Start() {
        Startup();
    }

    protected virtual void Startup() {
        if (ovrHelper != null) {
            ovrHelper.SetLocomotorEnabled(false);
        }

        var fadeDuration = SceneTransitionData.GetFadeInDuration();
        SceneTransitionData.SetFadeInDuration(0f);
        if (canvasFader != null && fadeDuration > 0f) {
            canvasFader.FadeIn(fadeDuration);
        }

        CanvasHelper.SetCanvasEnabled(menuCanvas, true);
        SetActivePage(Page.First);

        ConfigureButtonMappings();
    }

    protected virtual void SetActivePage(Page page) {
        if (firstPage != null) {
            firstPage.SetActive(page == Page.First);
        }

        if (secondPage != null) {
            secondPage.SetActive(page == Page.Second);
        }

        if (feedbackPage != null) {
            feedbackPage.SetActive(page == Page.Feedback);
        }
    }

    public virtual async void ShowSummary(SummaryData summaryData) {
        this.summaryData = summaryData;

        if (summaryData.FadeInDuration > 0f) {
            if (canvasFader != null) {
                await canvasFader.FadeIn(summaryData.FadeInDuration);
            }
        }

        if (menuCanvas != null) {
            CanvasHelper.SetCanvasEnabled(menuCanvas, true);
        }
        SetActivePage(Page.Feedback);

        if (feedbackTextContainer != null) {
            feedbackTextContainer.text = summaryData.Summary;
        }

        if (StarsContainer != null) {
            foreach (Transform child in StarsContainer) {
                Destroy(child.gameObject);
            }
            for (int i = 0; i < 5; i++) {
                Image starPrefab = i < summaryData.Stars ? FilledStar : Star;
                Instantiate(starPrefab, StarsContainer);
            }
        }
    }

    protected virtual async void GoBackToLobby() {
        if (menuCanvas != null) {
            CanvasHelper.SetCanvasEnabled(menuCanvas, false);
        }
        if (canvasFader != null) {
            await canvasFader.FadeOut(fadeDuration);
            SceneTransitionData.SetFadeInDuration(fadeDuration);
        }
        SceneManager.LoadScene("LoadingRoom");
    }

    protected virtual async void RestartScenario() {
        if (canvasFader != null) {
            await canvasFader.FadeOut(fadeDuration);
            SceneTransitionData.SetFadeInDuration(fadeDuration);
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    protected virtual void StartScenario() {
        if (ovrHelper != null) {
            ovrHelper.SetLocomotorEnabled(true);
        }

        if (menuCanvas != null) {
            CanvasHelper.SetCanvasEnabled(menuCanvas, false);
        }

        if (beatController != null) {
            beatController.SetEngineActive(true);
        }
    }

    protected virtual void ConfigureButtonMappings() {
        AddSingleListener(feedbackScrollUp, ScrollFeedbackUp);
        AddSingleListener(feedbackScrollDown, ScrollFeedbackDown);
    }

    protected virtual void ScrollFeedbackUp() {
        feedbackScrollRect.verticalNormalizedPosition += 0.075f;
    }

    protected virtual void ScrollFeedbackDown() {
        feedbackScrollRect.verticalNormalizedPosition -= 0.075f;
    }

    protected static void AddSingleListener(Button button, UnityEngine.Events.UnityAction action) {
        if (button == null) {
            return;
        }

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    protected enum Page {
        First,
        Second,
        Feedback
    }

    public class SummaryData {
        public string Summary;
        public string DebugSummary;
        public int Stars;
        public float FadeInDuration;

        public SummaryData(string summary, int stars, float fadeInDuration) {
            Summary = summary;
            Stars = stars;
            FadeInDuration = fadeInDuration;
        }
    }
}