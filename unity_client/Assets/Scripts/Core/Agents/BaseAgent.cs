using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using VKU.BeatEngine.Shared;

/// <summary>
/// Base class for all agent behaviors
/// </summary>
[RequireComponent(typeof(AudioSource))]
public abstract class BaseAgent : MonoBehaviour {


    [Header("Agent Information")]
    [SerializeField] protected string agentName;
    [Tooltip("If true, the agent will basicly only be used as a audio source")]
    [SerializeField] private bool isDummyAgent = false;
    [Tooltip("If true, the agent will be considered for arousal targets. Ignored for dummy agents is true")]
    [SerializeField] private bool isArousalTarget = true;

    [Header("Animation Settings")]
    [SerializeField] protected Animator animator;
    [SerializeField] protected CharacterFocusHandler characterFocusHandler;
    protected Emotions emotions;

    [Header("Movement Settings")]
    [SerializeField, Min(0f)] private float rotateToTargetDuration = 0.25f;

    public bool IsDummyAgent => isDummyAgent;
    public bool IsArousalTarget => isArousalTarget;
    public event Action<float> OnArousalChanged;

    private BeatController beatController;
    private VoiceSessionManager voiceSessionManager;

    private const int MinArousal = 0;
    private const int MaxArousal = 100;
    private float arousal = 0;

    protected bool isInViewport = false;
    public bool IsInViewport => isInViewport;
    public string AgentName => agentName;
    public string Mood =>
        arousal <= 33 ? "A" :     // Neutral
        arousal <= 66 ? "B" :     // Angry
        "C";                      // Very angry

    private float originalAudioVolume = 1f;
    public float AudioVolume => originalAudioVolume;

    public float Arousal => arousal;

    private Talk talk;
    private AudioSource agentAudioSource;
    private AudioClipManager clipManager;
    private IAudioPathResolver pathResolver;
    private NavMeshAgent navMeshAgent;

    protected virtual void Awake() {
        clipManager = ServiceLocator.GetOrFind<AudioClipManager>();
        pathResolver = ServiceLocator.GetOrFind<IAudioPathResolver>();
        beatController = ServiceLocator.GetOrFind<BeatController>();
        voiceSessionManager = ServiceLocator.GetOrFind<VoiceSessionManager>();
        TryGetComponent(out navMeshAgent);

        SetupAnimator();
        InitializeAgent();
    }

    void OnEnable() {
        if (beatController != null) {
            beatController.OnBeatChangedEvent += OnBeatChanged;
        }
        if (voiceSessionManager != null) {
            voiceSessionManager.OnSessionStateChanged += OnVoiceSessionStateChanged;
        }
    }

    void OnDisable() {
        if (beatController != null) {
            beatController.OnBeatChangedEvent -= OnBeatChanged;
        }
        if (voiceSessionManager != null) {
            voiceSessionManager.OnSessionStateChanged -= OnVoiceSessionStateChanged;
        }
    }

    protected virtual void Update() {
        UpdateAgentBehavior();
    }

    #region Initialization

    protected virtual void InitializeAgent() {
        if (string.IsNullOrEmpty(agentName)) {
            agentName = gameObject.name;
        }
        TryGetComponent<Talk>(out talk);
        emotions = GetComponentInChildren<Emotions>();
        agentAudioSource = GetComponent<AudioSource>();
        originalAudioVolume = agentAudioSource.volume;
    }

    protected virtual void SetupAnimator() {
        if (animator == null) {
            TryGetComponent(out animator);
        }
        if (animator != null) {
            // Setup any animator-specific initialization
        }
    }

    #endregion

    #region Private Methods
    private Transform FindChildByName(Transform parent, string name) {
        // Check direct children first
        for (int i = 0; i < parent.childCount; i++) {
            Transform child = parent.GetChild(i);
            if (child.name == name) {
                return child;
            }
        }

        // Recursively search in children
        for (int i = 0; i < parent.childCount; i++) {
            Transform result = FindChildByName(parent.GetChild(i), name);
            if (result != null) {
                return result;
            }
        }

        return null;
    }

    protected IEnumerator FloatAndDestroy(GameObject iconObject) {
        float duration = 1.3f;
        float floatSpeed = 0.25f;
        float elapsed = 0f;
        Vector3 startPosition = iconObject.transform.position;
        SpriteRenderer spriteRenderer = iconObject.GetComponent<SpriteRenderer>();

        while (elapsed < duration) {
            elapsed += Time.deltaTime;

            // Float upward
            iconObject.transform.position = startPosition + Vector3.up * (floatSpeed * elapsed);

            // Make icon face the camera
            iconObject.transform.LookAt(CameraProvider.Camera.transform);
            iconObject.transform.Rotate(0, 180, 0); // Flip to face camera correctly

            // Fade out
            if (spriteRenderer != null) {
                Color color = spriteRenderer.color;
                color.a = Mathf.Clamp(1.2f - (elapsed / duration), 0f, 1f);
                spriteRenderer.color = color;
            }

            yield return null;
        }

        // Destroy the icon after duration
        Destroy(iconObject);
    }

    private void OnBeatChanged(int beat) {
        if (animator != null) {
            animator.SetInteger("Beat", beat);
        }
    }

    private void OnVoiceSessionStateChanged(VoiceSessionData session) {
        if (session != null && animator != null) {
            animator.SetBool("IsListening", !session.IsCompleted);
        }
    }

    private void SetIsTalking(bool isTalking) {
        if (talk != null) {
            talk.isTalking = isTalking;
        }
        if (animator != null) {
            animator.SetBool("IsTalking", isTalking);
        }
    }

    #endregion

    #region Abstract Methods

    protected abstract void UpdateAgentBehavior();

    #endregion

    #region Public API

    public virtual void OnBeingInViewport() {
        isInViewport = true;
    }

    public virtual void OnNotBeingInViewport() {
        isInViewport = false;
    }

    public virtual float GetDistanceToPlayer() {
        return Vector3.Distance(transform.position, CameraProvider.Camera.transform.position);
    }

    public float SetArousal(float value) {
        var before = arousal;
        arousal = Mathf.Clamp(value, MinArousal, MaxArousal);
        InGameDebugConsole.UpdateVariable(AgentName, arousal.ToString());
        if (animator != null) {
            animator.SetFloat("Arousal", Mathf.Floor(arousal));
            var layerIndex = animator.GetLayerIndex("Angry");
            if (layerIndex != -1) {
                float angryWeight;
                if (arousal <= 33) {
                    angryWeight = 0.33f;
                } else if (arousal <= 66) {
                    angryWeight = 0.66f;
                } else {
                    angryWeight = 1f;
                }
                animator.SetLayerWeight(layerIndex, angryWeight);
            }
        }
        if (arousal != before) {
            OnArousalChanged?.Invoke(arousal);
        }
        return arousal;
    }

    public float IncreaseArousal(float delta) {
        return SetArousal(arousal + delta);
    }

    public virtual float GetAngleToPlayer() {
        var targetPosition = GetHeadPosition() ?? transform.position;
        var camera = CameraProvider.Camera;
        Vector3 forward = camera.transform.forward;
        Vector3 cameraToAgent = (targetPosition - camera.transform.position).normalized;
        float angle = Vector3.Angle(forward, cameraToAgent);
        return angle;
    }

    public virtual async Task PlayAudio(string audioClip, float? overrideVolume = null, float startTime = 0f) {
        if (string.IsNullOrEmpty(audioClip)) {
            return;
        }

        var clipPath = pathResolver.GetNpcClipPath(audioClip);
        var clip = await clipManager.LoadAndCacheClip(clipPath);
        if (clip == null) {
            Debug.LogWarning($"BaseAgent.PlayAudio: Audio clip '{clipPath}' not found");
            return;
        }

        agentAudioSource.clip = clip;
        agentAudioSource.volume = overrideVolume ?? AudioVolume;
        if (startTime > 0f && startTime < clip.length) {
            agentAudioSource.time = startTime;
        }

        SetIsTalking(true);
        agentAudioSource.Play();

        while (agentAudioSource.isPlaying) {
            await Task.Yield();
        }

        SetIsTalking(false);
    }

    public virtual void StopPlayingAudio() {
        if (agentAudioSource != null && agentAudioSource.isPlaying) {
            agentAudioSource.Stop();
        }
        SetIsTalking(false);
    }

    public bool IsPlayingAudio() => agentAudioSource.isPlaying;

    public virtual void TriggerAnimation(string triggerName) {
        if (animator != null && !string.IsNullOrEmpty(triggerName)) {
            animator.SetTrigger(triggerName);
        }
    }

    public virtual async Task PlayAnimation(string animationName, bool crossFade = false) {
        if (animator == null || string.IsNullOrEmpty(animationName)) {
            return;
        }

        if (crossFade) {
            animator.CrossFadeInFixedTime(animationName, 0.25f, -1);
        } else {
            animator.Play(animationName, -1, 0f);
        }

        // Wait to end-of-frame
        await Task.Yield();
        var hasStarted = false;
        var frames = 0;

        while (true) {
            var state = animator.GetCurrentAnimatorStateInfo(0);

            if (!hasStarted) {
                hasStarted = state.IsName(animationName);
            }

            // Break if the animation has started and is complete or the animation has changed
            if (hasStarted && (state.normalizedTime >= 1.0f || !state.IsName(animationName))) {
                break;
            }

            if (frames++ > 10 && !hasStarted) {
                // The animation isn't starting, break
                break;
            }

            await Task.Yield();
            if (animator == null || !animator.enabled || !Application.isPlaying) break;
        }
    }

    public virtual bool ReturnToIdleIfPlaying(string animationName) {
        if (animator == null || string.IsNullOrEmpty(animationName)) {
            return false;
        }
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName(animationName)) {
            return false;
        }
        animator.SetTrigger("ReturnToIdle");
        return true;
    }

    public virtual void Teleport(Transform target) {
        transform.position = target.position;
        transform.rotation = target.rotation;
    }

    public virtual async Task MoveToPosition(GameObject target) {
        if (navMeshAgent == null) {
            Debug.LogWarning("BaseAgent.MoveToPosition: NavMeshAgent not found");
            return;
        }

        navMeshAgent.destination = target.transform.position;

        if (animator != null) {
            animator.SetBool("IsWalking", true);
        }

        var loopCounter = 0;

        while (navMeshAgent.pathPending ||
                navMeshAgent.remainingDistance > navMeshAgent.stoppingDistance ||
                (navMeshAgent.hasPath && navMeshAgent.velocity.sqrMagnitude > 0.1f)) {
            if (animator != null) {
                animator.SetFloat("WalkSpeed", navMeshAgent.velocity.magnitude);
            }
            await Task.Yield();

            if (++loopCounter % 30 == 0) {
                // Don't update destination every frame. That will cause NavMeshAgent to never consider the destination as reached.
                navMeshAgent.destination = target.transform.position;
            }
        }

        if (animator != null) {
            animator.SetBool("IsWalking", false);
        }

        if (rotateToTargetDuration <= 0f) {
            transform.rotation = target.transform.rotation;
            return;
        }

        Quaternion startRotation = transform.rotation;
        Quaternion endRotation = target.transform.rotation;

        float elapsed = 0f;
        while (elapsed < rotateToTargetDuration) {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / rotateToTargetDuration);
            transform.rotation = Quaternion.Slerp(startRotation, endRotation, t);
            await Task.Yield();
        }

        navMeshAgent.ResetPath();
        transform.rotation = endRotation;
    }

    public virtual bool IsLookingAtCamera() {
        if (characterFocusHandler != null) {
            return characterFocusHandler.IsLookingAtCamera();
        }
        return false;
    }

    public virtual void LookAtCamera(float duration = -1f) {
        if (characterFocusHandler != null && !characterFocusHandler.IsLookingAtCamera()) {
            characterFocusHandler.LookAtCamera(duration);
        }
    }

    public virtual void StopLookingAtCamera() {
        if (characterFocusHandler != null) {
            characterFocusHandler.StopLookingAtCamera();
        }
    }

    public Transform GetHead() {
        Transform head = FindChildByName(transform, "head");
        return head;
    }

    public Vector3? GetHeadPosition() {
        Transform head = GetHead();
        if (head != null) {
            return head.position;
        }
        return null;
    }

    public virtual void SetFocus(GameObject focusObject, int layer, float duration, float weight) {
        if (characterFocusHandler != null) {
            characterFocusHandler.SetFocus(focusObject, layer, duration, weight);
        }
    }

    [ContextMenu("Spawn Emotion Icon")]
    private void TestSpawnEmotionIcon() {
        SpawnEmotionIcon(Emotion.Sad);
    }

    [ContextMenu("Test Play Animation")]
    private void TestPlayAnimation() {
        _ = PlayAnimation("Dante_Reach_For_Eraser");
    }

    public void SpawnEmotionIcon(Emotion emotion) {
        string iconName = emotion switch {
            Emotion.Sad => "emotion_sad",
            Emotion.Happy => "emotion_happy",
            Emotion.Neutral => "emotion_neutral",
            _ => throw new ArgumentException("Invalid emotion")
        };

        // Load sprite from Resources
        Sprite iconSprite = Resources.Load<Sprite>($"Icons/{iconName}");
        if (iconSprite == null) {
            Debug.LogWarning($"Icon '{iconName}' not found in Resources/Icons");
            return;
        }

        Vector3 spawnPosition = (GetHeadPosition() ?? transform.position) + Vector3.up * 0.08f;

        GameObject iconObject = new($"FloatingIcon_{iconName}");
        iconObject.transform.localScale = Vector3.one * 0.0075f;  // Set appropriate scale for the icon (make it small)
        iconObject.transform.SetPositionAndRotation(spawnPosition, Quaternion.identity);

        // Add SpriteRenderer component
        SpriteRenderer spriteRenderer = iconObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = iconSprite;

        // Start floating animation coroutine
        StartCoroutine(FloatAndDestroy(iconObject));
    }

    public virtual void SetEmotionAngryWeight(float value) {
        emotions.SetAngryWeight(value);
    }

    #endregion

}

public enum Emotion {
    Sad,
    Happy,
    Neutral
}