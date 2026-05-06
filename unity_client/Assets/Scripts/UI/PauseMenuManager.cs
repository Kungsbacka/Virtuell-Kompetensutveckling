using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages the VR menu system activated by OVRInput.Button.Start
/// </summary>
public class PauseMenuManager : MonoBehaviour {

    private BeatController beatController;

    [Header("Menu References")]
    [SerializeField] private OVROverlayCanvas menuCanvas;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button restartScenarioButton;
    [SerializeField] private Button lobbyButton;
    [SerializeField] private Toggle showTriggeredIntentToggle;
    [SerializeField] private LatestIntentReceiver latestIntentReceiver;

    private bool isMenuOpen = false;
    private ScenarioController scenarioController;

    public bool IsMenuOpen => isMenuOpen;

    private void Awake() {
        beatController = ServiceLocator.GetOrFind<BeatController>();
        scenarioController = ServiceLocator.GetOrFind<ScenarioController>();
        if (latestIntentReceiver == null) {
            latestIntentReceiver = FindFirstObjectByType<LatestIntentReceiver>();
        }
        SetupUIElements();

        // Initialize menu
        CanvasHelper.SetCanvasEnabled(menuCanvas, false);
    }

    private void Start() {
        SyncShowTriggeredIntentToggle();
    }

    private void OnDestroy() {
        if (restartScenarioButton != null) {
            restartScenarioButton.onClick.RemoveListener(RestartScenario);
        }

        if (lobbyButton != null) {
            lobbyButton.onClick.RemoveListener(GoToLoadingRoomScene);
        }

        if (showTriggeredIntentToggle != null) {
            showTriggeredIntentToggle.onValueChanged.RemoveListener(OnShowTriggeredIntentChanged);
        }
    }

    private void Update() {
        // Check for menu toggle input
        if (OVRInput.GetDown(OVRInput.Button.Start)) {
            ToggleMenu();
        }
    }

    public void ToggleMenu() {
        if (!beatController.IsEngineActive) {
            return;
        }

        if (isMenuOpen) {
            CloseMenu();
        } else {
            OpenMenu();
        }
    }

    public void OpenMenu() {
        if (isMenuOpen || menuCanvas == null) return;

        isMenuOpen = true;

        // Show menu
        CanvasHelper.SetCanvasEnabled(menuCanvas, true);

        Debug.Log("VR Menu opened");
    }

    public void CloseMenu() {
        if (!isMenuOpen || menuCanvas == null) return;

        isMenuOpen = false;

        // Hide menu
        CanvasHelper.SetCanvasEnabled(menuCanvas, false);

        Debug.Log("VR Menu closed");
    }

    private void SetupUIElements() {
        if (closeButton != null) {
            closeButton.onClick.AddListener(CloseMenu);
        }

        if (restartScenarioButton != null) {
            restartScenarioButton.onClick.AddListener(RestartScenario);
        }

        if (lobbyButton != null) {
            lobbyButton.onClick.AddListener(GoToLoadingRoomScene);
        }

        if (showTriggeredIntentToggle != null) {
            SyncShowTriggeredIntentToggle();
            showTriggeredIntentToggle.onValueChanged.AddListener(OnShowTriggeredIntentChanged);
        }
    }

    private void SyncShowTriggeredIntentToggle() {
        if (showTriggeredIntentToggle == null) {
            return;
        }

        if (latestIntentReceiver == null) {
            latestIntentReceiver = ServiceLocator.GetOrFind<LatestIntentReceiver>();
        }

        if (latestIntentReceiver != null) {
            showTriggeredIntentToggle.SetIsOnWithoutNotify(latestIntentReceiver.ShowTriggeredIntent);
        } else {
            showTriggeredIntentToggle.SetIsOnWithoutNotify(LatestIntentReceiver.GetPersistedShowTriggeredIntent());
        }
    }

    private void OnShowTriggeredIntentChanged(bool shouldShowTriggeredIntent) {
        if (latestIntentReceiver != null) {
            latestIntentReceiver.SetShowTriggeredIntent(shouldShowTriggeredIntent);
        }
    }

    // Public methods for menu actions
    public void RestartScenario() {
        if (scenarioController != null) {
            scenarioController.ResetScenario();
        }
        CloseMenu();
    }

    public void GoToLoadingRoomScene() {
        SceneManager.LoadScene("LoadingRoom");
    }
}
