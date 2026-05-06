using UnityEngine;
using VKU.BeatEngine;

/// <summary>
/// Initializes and registers all services at startup
/// </summary>
public class ServiceInitializer : MonoBehaviour {
    [Header("Service References")]
    [SerializeField] private BeatEngine beatEngine;
    [SerializeField] private ISystemPromptProvider systemPromptProvider;
    [SerializeField] private CameraZoneChecker cameraZoneChecker;
    [SerializeField] private AgentManager agentManager;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private ScenarioController scenarioController;
    [SerializeField] private VoiceSessionManager voiceSessionManager;
    [SerializeField] private VoiceProcessor voiceProcessor;
    [SerializeField] private InGameDebugConsole debugConsole;
    [SerializeField] private ActionManager actionManager;
    [SerializeField] private InternetDetector internetDetector;
    [SerializeField] private AppMicrophone microphone;
    [SerializeField] private VoiceApiClient voiceApiClient;
    [SerializeField] private CanvasFader canvasFader;
    [SerializeField] private OvrHelper ovrHelper;

    private void Awake() {
        RegisterServices();
    }

    private void RegisterServices() {
        // Register core services
        if (beatEngine != null) {
            ServiceLocator.Register(beatEngine);
        }

        if (cameraZoneChecker != null) {
            ServiceLocator.Register(cameraZoneChecker);
        }

        if (agentManager != null) {
            ServiceLocator.Register(agentManager);
        }

        if (audioManager != null) {
            ServiceLocator.Register(audioManager);
        }

        if (scenarioController != null) {
            ServiceLocator.Register(scenarioController);
        }

        if (voiceSessionManager != null) {
            ServiceLocator.Register(voiceSessionManager);
        }

        if (voiceProcessor != null) {
            ServiceLocator.Register(voiceProcessor);
        }

        if (debugConsole != null) {
            ServiceLocator.Register(debugConsole);
        }

        if (actionManager != null) {
            ServiceLocator.Register(actionManager);
        }

        if (internetDetector != null) {
            ServiceLocator.Register(internetDetector);
        }

        if (microphone != null) {
            ServiceLocator.Register(microphone);
        }

        if (voiceApiClient != null) {
            ServiceLocator.Register(voiceApiClient);
        }

        if (canvasFader != null) {
            ServiceLocator.Register(canvasFader);
        }

        if (ovrHelper != null) {
            ServiceLocator.Register(ovrHelper);
        }

        Debug.Log("All services registered successfully");
    }

    private void OnDestroy() {
        ServiceLocator.Clear();
    }
}
