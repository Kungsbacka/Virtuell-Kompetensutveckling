using TMPro;
using UnityEngine;

/// <summary>
/// Base class for floating labels.
/// </summary>
public class FloatingLabel : MonoBehaviour {

    [Header("Nameplate Settings")]
    [SerializeField] private float heightOffset = 0.3f;
    [SerializeField] private float fontSize = 1.6f;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private float outlineWidth = 0.6f;
    [SerializeField] private Color outlineColor = Color.black;
    [SerializeField] private bool keepConstantScreenSize = true;
    [SerializeField] private float scalePerMeter = 0.13f;
    [SerializeField] private float minScale = 0.4f;
    [SerializeField] private float maxScale = 1.0f;
    [SerializeField] private float minOutlineScale = 0.5f;
    [SerializeField] private float maxOutlineScale = 1.2f;
    [SerializeField] private float minDistance = 0.5f;
    private Transform anchorTransform;

    private Transform labelTransform;
    private TextMeshPro labelTextMesh;
    private string label;

    public void Initialize(string label, Transform anchor) {
        this.label = label;
        anchorTransform = anchor;
        SetupNameplate();
    }

    private void LateUpdate() {
        UpdateNameplateTransform();
    }

    private void SetupNameplate() {
        if (labelTextMesh != null) {
            // Already initialized, just update the text
            labelTextMesh.SetText(label);
            return;
        }

        GameObject labelObject = new("FloatingLabel");
        labelObject.transform.SetParent(transform, false);
        labelTextMesh = labelObject.AddComponent<TextMeshPro>();
        labelTransform = labelTextMesh.transform;

        labelTextMesh.SetText(label);
        labelTextMesh.fontSize = fontSize;
        labelTextMesh.color = textColor;
        labelTextMesh.alignment = TextAlignmentOptions.Center;
        labelTextMesh.textWrappingMode = TextWrappingModes.NoWrap;
        labelTextMesh.raycastTarget = false;
        if (outlineWidth > 0f) {
            var material = labelTextMesh.fontMaterial;
            material.SetFloat("_FaceDilate", 0.2f);
            material.SetColor("_OutlineColor", outlineColor);
            material.SetFloat("_OutlineWidth", outlineWidth);
            material.EnableKeyword("OUTLINE_ON");
            labelTextMesh.UpdateMeshPadding();
        }
    }

    protected void SetCustomTextColor(Color? color) {
        if (labelTextMesh != null) {
            var finalColor = color != null ? color.Value : textColor;
            labelTextMesh.color = finalColor;
        }
    }

    protected virtual float GetCustomScaleFactor() {
        return 1.0f;
    }

    private void UpdateNameplateTransform() {
        if (labelTransform == null) {
            return;
        }

        Vector3 basePosition = anchorTransform != null
            ? anchorTransform.position
            : transform.position + Vector3.up * 1.8f;
        labelTransform.position = basePosition + Vector3.up * heightOffset;

        var camera = CameraProvider.Camera;

        Vector3 direction = labelTransform.position - camera.transform.position;
        if (direction.sqrMagnitude < 0.0001f) {
            return;
        }

        labelTransform.rotation = Quaternion.LookRotation(direction);

        if (keepConstantScreenSize) {
            float distance = Mathf.Max(minDistance, direction.magnitude);
            float scale = Mathf.Clamp(distance * scalePerMeter, minScale, maxScale);
            float finalScale = GetCustomScaleFactor() * scale;
            labelTransform.localScale = Vector3.one * finalScale;
            if (outlineWidth > 0f) {
                float outlineScale = Mathf.Clamp(distance * scalePerMeter, minOutlineScale, maxOutlineScale);
                var material = labelTextMesh.fontMaterial;
                material.SetFloat("_OutlineWidth", outlineWidth * outlineScale);
            }
        }
    }
}
