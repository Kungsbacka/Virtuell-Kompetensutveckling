using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class CharacterFocus : MonoBehaviour {
    [SerializeField] private EyesFollow eyesFollow;
    [SerializeField] private MultiAimConstraint headConstraint;
    [SerializeField] private MultiAimConstraint neckConstraint;
    [SerializeField] private GameObject headFocusObject;
    [SerializeField] private GameObject eyeFocusObject;
    [SerializeField] private GameObject wantedFocusObject;
    [SerializeField] private AnimationCurve animationCurve;

    public bool IsLookingAtCamera =>
        wantedFocusObject != null &&
        wantedFocusObject == CameraProvider.Camera.gameObject;

    private struct FocusLayerEntry {
        public GameObject target;
        public float weight;
        public float remainingDuration;
        public bool isInfinite;
    }

    private readonly Dictionary<int, FocusLayerEntry> focusLayers = new();
    private float currentWeight;
    private float wantedWeight;
    private int? activeLayer;
    private bool focusLocked;
    private float focusSpeed = 3f;

    private void Update() {
        UpdateLayerDurations();

        if (focusLocked && wantedFocusObject != null) {
            headFocusObject.transform.position = wantedFocusObject.transform.position;
            eyeFocusObject.transform.position = wantedFocusObject.transform.position;
        }
    }

    private void UpdateLayerDurations() {
        if (focusLayers.Count == 0) {
            return;
        }

        bool removedActive = false;
        var keys = new List<int>(focusLayers.Keys);
        foreach (var layer in keys) {
            var entry = focusLayers[layer];
            if (entry.isInfinite) {
                continue;
            }

            entry.remainingDuration -= Time.deltaTime;
            if (entry.remainingDuration <= 0f) {
                focusLayers.Remove(layer);
                if (activeLayer.HasValue && activeLayer.Value == layer) {
                    removedActive = true;
                }
                continue;
            }

            focusLayers[layer] = entry;
        }

        if (removedActive || (activeLayer.HasValue && !focusLayers.ContainsKey(activeLayer.Value))) {
            activeLayer = null;
            SelectNextActiveLayer();
        }
    }

    private void SelectNextActiveLayer() {
        if (focusLayers.Count == 0) {
            StartUnfocusTransition();
            return;
        }

        int topLayer = int.MinValue;
        foreach (var pair in focusLayers) {
            if (pair.Key > topLayer) {
                topLayer = pair.Key;
            }
        }

        activeLayer = topLayer;
        StartFocusTransition(focusLayers[topLayer]);
    }

    private void StartFocusTransition(FocusLayerEntry entry) {
        StopAllCoroutines();
        focusLocked = false;
        wantedFocusObject = entry.target;
        wantedWeight = entry.weight;

        if (wantedFocusObject != null) {
            StartCoroutine(AnimateFocusObject(wantedFocusObject, wantedWeight, currentWeight));
        } else {
            StartUnfocusTransition();
        }
    }

    private void StartUnfocusTransition() {
        StopAllCoroutines();
        focusLocked = false;
        wantedFocusObject = null;
        StartCoroutine(Unfocus());
    }

    private static bool IsInfiniteDuration(float duration) {
        return duration <= 0f || duration >= float.MaxValue || float.IsPositiveInfinity(duration);
    }

    IEnumerator AnimateFocusObject(GameObject targetObject, float targetWeight, float startWeight) {
        Vector3 headFocusStartPos = headFocusObject.transform.position;
        Vector3 eyeFocusStartPos = eyeFocusObject.transform.position;
        float t = 0f;
        float lastWeight = startWeight;

        while (t < 1f) {
            t += Time.deltaTime * focusSpeed;
            if (wantedFocusObject == null || targetObject == null) {
                yield break;
            }

            headFocusObject.transform.position = Vector3.Lerp(headFocusStartPos, targetObject.transform.position, t);
            eyeFocusObject.transform.position = Vector3.Lerp(eyeFocusStartPos, targetObject.transform.position, t);
            currentWeight = Mathf.Lerp(lastWeight, targetWeight, t);

            if (t > 0.5f) {
                eyesFollow.active = true;
            }

            headConstraint.weight = animationCurve.Evaluate(currentWeight);
            neckConstraint.weight = animationCurve.Evaluate(currentWeight * 0.35f);
            yield return null;
        }
        if (wantedFocusObject != null && (headFocusObject.transform.position - wantedFocusObject.transform.position).sqrMagnitude < 0.05f) {
            focusLocked = true;
        } else if (wantedFocusObject != null) {
            StopAllCoroutines();
            StartCoroutine(AnimateFocusObject(wantedFocusObject, wantedWeight, currentWeight));
        }
    }

    IEnumerator Unfocus() {
        float lastWeight = currentWeight;
        wantedWeight = 0f;
        float t = 0f;

        while (t < 1f) {
            t += Time.deltaTime * focusSpeed;
            currentWeight = Mathf.Lerp(lastWeight, wantedWeight, t);

            headConstraint.weight = animationCurve.Evaluate(currentWeight);
            neckConstraint.weight = animationCurve.Evaluate(currentWeight * 0.35f);
            yield return null;
        }
    }

    public void SetFocus(GameObject focusObject, int layer, float duration, float weight) {
        if (focusObject == null) {
            if (focusLayers.Remove(layer) && activeLayer == layer) {
                activeLayer = null;
                SelectNextActiveLayer();
            }
            return;
        }

        var entry = new FocusLayerEntry {
            target = focusObject,
            weight = weight,
            remainingDuration = duration,
            isInfinite = IsInfiniteDuration(duration)
        };
        focusLayers[layer] = entry;

        if (!activeLayer.HasValue || layer >= activeLayer.Value) {
            activeLayer = layer;
            StartFocusTransition(entry);
        }
    }
}
