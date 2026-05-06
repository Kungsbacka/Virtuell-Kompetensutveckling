using UnityEngine;
using TMPro;
using System;

/// <summary>
/// Triggers a UnityEvent when a configurable OVR button is pressed and displays a prompt text.
/// </summary>
public class ButtonPromptTrigger : MonoBehaviour {

    [Header("Button Configuration")]
    [SerializeField] private OVRInput.Button triggerButton = OVRInput.Button.PrimaryIndexTrigger;

    [Header("UI Configuration")]
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private string textTemplate = "Press [TriggerButton]";

    [Header("Text Configuration")]
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color outlineColor = Color.black;
    [SerializeField] private float outlineWidth = 0.6f;

    public event Action OnButtonPressed;

    private void Start() {
        UpdatePromptText();
    }

    private void Update() {
        if (OVRInput.GetDown(triggerButton)) {
            OnButtonPressed?.Invoke();
        }
    }

    /// <summary>
    /// Updates the prompt text, replacing [TriggerButton] with readable button name.
    /// </summary>
    private void UpdatePromptText() {
        if (promptText == null) return;

        string buttonName = GetButtonDisplayName(triggerButton);
        string displayText = textTemplate.Replace("[TriggerButton]", buttonName);
        promptText.text = displayText;
        promptText.color = textColor;
        if (outlineWidth > 0f) {
            var material = promptText.fontMaterial;
            material.SetFloat("_FaceDilate", 0.2f);
            material.SetColor("_OutlineColor", outlineColor);
            material.SetFloat("_OutlineWidth", outlineWidth);
            material.EnableKeyword("OUTLINE_ON");
            promptText.UpdateMeshPadding();
        }
    }

    /// <summary>
    /// Converts OVRInput.Button enum to readable Swedish text.
    /// </summary>
    private string GetButtonDisplayName(OVRInput.Button button) {
        return button switch {
            OVRInput.Button.One => "A",
            OVRInput.Button.Two => "B",
            OVRInput.Button.Three => "X",
            OVRInput.Button.Four => "Y",
            OVRInput.Button.PrimaryIndexTrigger => "Vänster trigger",
            OVRInput.Button.PrimaryHandTrigger => "Vänster handtrigger",
            OVRInput.Button.PrimaryThumbstick => "Vänster thumbstick",
            OVRInput.Button.PrimaryThumbstickUp => "Vänster thumbstick Upp",
            OVRInput.Button.PrimaryThumbstickDown => "Vänster thumbstick Ner",
            OVRInput.Button.PrimaryThumbstickLeft => "Vänster thumbstick Vänster",
            OVRInput.Button.PrimaryThumbstickRight => "Vänster thumbstick Höger",
            OVRInput.Button.SecondaryIndexTrigger => "Höger trigger",
            OVRInput.Button.SecondaryHandTrigger => "Höger handtrigger",
            OVRInput.Button.SecondaryThumbstick => "Höger thumbstick",
            OVRInput.Button.SecondaryThumbstickUp => "Höger thumbstick Upp",
            OVRInput.Button.SecondaryThumbstickDown => "Höger thumbstick Ner",
            OVRInput.Button.SecondaryThumbstickLeft => "Höger thumbstick Vänster",
            OVRInput.Button.SecondaryThumbstickRight => "Höger thumbstick Höger",
            OVRInput.Button.Start => "Start",
            OVRInput.Button.Back => "Back",
            _ => button.ToString()
        };
    }

    /// <summary>
    /// Public method to update the text template at runtime.
    /// </summary>
    public void SetTextTemplate(string template) {
        textTemplate = template;
        UpdatePromptText();
    }

    /// <summary>
    /// Public method to update the trigger button at runtime.
    /// </summary>
    public void SetTriggerButton(OVRInput.Button button) {
        triggerButton = button;
        UpdatePromptText();
    }
}
