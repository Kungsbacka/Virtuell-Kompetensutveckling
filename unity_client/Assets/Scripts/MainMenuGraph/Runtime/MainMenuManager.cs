using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour, IMainMenuInterface {
    private const float DEFAULT_FADE_DURATION = 0.8f;
    private enum FadeMode {
        FromBlack,
        ToBlack
    }

    private static bool hasReachedMainMenu = false;
    public RuntimeMainMenuGraph RuntimeGraph;

    [Header("UI")]
    [SerializeField] private LayoutGroup ContentLayoutGroup;
    [SerializeField] private Button BackButton;

    [Header("Voice Calibration")]
    [SerializeField] private VoiceCalibration voiceCalibration;

    private readonly Dictionary<string, RuntimeNode> nodeLookup = new();
    private RuntimeNode currentNode;

    void OnEnable() {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        var fadeDuration = SceneTransitionData.GetFadeInDuration();
        if (fadeDuration > 0f) {
            _ = FadeScreen(FadeMode.FromBlack, fadeDuration);
        }
        SceneTransitionData.SetFadeInDuration(0f);
    }

    private void Start() {
        foreach (var node in RuntimeGraph.Nodes) {
            nodeLookup[node.NodeId] = node;
        }

        if (hasReachedMainMenu && !string.IsNullOrEmpty(RuntimeGraph.MainMenuNodeId)) {
            LoadNode(RuntimeGraph.MainMenuNodeId);
        } else if (!string.IsNullOrEmpty(RuntimeGraph.EntryNodeId)) {
            LoadNode(RuntimeGraph.EntryNodeId);
        }
    }

    private void LoadNode(string nodeId) {
        if (nodeLookup.TryGetValue(nodeId, out var node)) {
            currentNode = node;
            if (currentNode is RuntimeMainMenuNode mainMenuNode) {
                RunMainMenuNode(mainMenuNode);
            } else if (currentNode is RuntimeActionNode actionNode) {
                RunActionNode(actionNode);
            } else if (currentNode is RuntimeLoadSceneNode loadSceneNode) {
                LoadScene(loadSceneNode.SceneName, loadSceneNode.FadeInDuration);
            } else {
                Debug.LogError($"Node with ID {nodeId} is not a valid node type");
            }
        } else {
            Debug.LogError($"Node with ID {nodeId} not found");
        }

        if (!hasReachedMainMenu && string.Equals(nodeId, RuntimeGraph.MainMenuNodeId, StringComparison.OrdinalIgnoreCase)) {
            hasReachedMainMenu = true;
        }
    }

    private void RunMainMenuNode(RuntimeMainMenuNode node) {
        BackButton.gameObject.SetActive(node.ShowBackButton);
        if (node.ShowBackButton) {
            BackButton.onClick.RemoveAllListeners();
            BackButton.onClick.AddListener(() => LoadNode(node.BackNodeId));
        }

        foreach (Transform child in ContentLayoutGroup.transform) {
            Destroy(child.gameObject);
        }

        if (node.Drawables.Count > 0) {
            foreach (var drawable in node.Drawables) {
                drawable.Populate(ContentLayoutGroup.transform, this);
            }
        }

        if (!string.IsNullOrEmpty(node.OnLoadActionNodeId)) {
            LoadNode(node.OnLoadActionNodeId);
        }
    }

    private void RunActionNode(RuntimeActionNode node) {
        node.Execute(this);
    }

    public void OnLoadNode(string nodeId) {
        LoadNode(nodeId);
    }

    public VoiceCalibration GetVoiceCalibration() {
        return voiceCalibration;
    }

    public RuntimeNode GetRuntimeNode(string nodeId) {
        return nodeLookup[nodeId];
    }

    private async void LoadScene(string sceneName, float fadeOutDuration = DEFAULT_FADE_DURATION) {
        if (fadeOutDuration > 0f) {
            await FadeScreen(FadeMode.ToBlack, fadeOutDuration);
        }
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>
    /// Fade the screen in or out using CanvasFader.
    /// </summary>
    /// <param name="fadeMode">direction of the fade</param>
    /// <param name="duration">duration of the fade</param>
    private async Task FadeScreen(FadeMode fadeMode, float duration) {
        var canvasFader = ServiceLocator.GetOrFind<CanvasFader>();
        if (canvasFader == null) {
            Debug.LogError("LoadingController: Cannot fade screen - CanvasFader not found in Scene.");
            return;
        }
        if (fadeMode == FadeMode.FromBlack) {
            await canvasFader.FadeIn(duration);
        } else {
            await canvasFader.FadeOut(duration);
        }
    }
}
