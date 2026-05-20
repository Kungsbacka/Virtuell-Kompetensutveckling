using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class RuntimeMainMenuGraph : ScriptableObject {
    public string EntryNodeId;
    public string MainMenuNodeId;
    [SerializeReference] public List<RuntimeNode> Nodes = new();
}

[Serializable]
public abstract class RuntimeNode {
    public string NodeId;
}

[Serializable]
public class RuntimeMainMenuNode : RuntimeNode {
    [SerializeReference] public List<RuntimeDrawable> Drawables = new();
    public string OnLoadActionNodeId;
    public string BackNodeId;
    public bool ShowBackButton => !string.IsNullOrEmpty(BackNodeId);
}

[Serializable]
public abstract class RuntimeDrawable {
    abstract public void Populate(Transform parent, IMainMenuInterface menuInterface);
}

[Serializable]
public class RuntimeButtonGroup : RuntimeDrawable {
    public List<RuntimeButton> Buttons = new();
    public float Spacing;

    public override void Populate(Transform parent, IMainMenuInterface menuInterface) {
        VerticalLayoutGroup layoutGroup = new GameObject("ButtonLayoutGroup").AddComponent<VerticalLayoutGroup>();
        Buttons.ForEach(button => button.Populate(layoutGroup.transform, menuInterface));
        layoutGroup.transform.SetParent(parent);
        layoutGroup.transform.localPosition = Vector3.zero;
        layoutGroup.transform.localScale = Vector3.one;
        layoutGroup.spacing = Spacing;
        layoutGroup.childAlignment = TextAnchor.MiddleCenter;
        layoutGroup.childControlHeight = false;
        layoutGroup.childControlWidth = false;
        layoutGroup.childForceExpandHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childScaleWidth = false;
        layoutGroup.childScaleHeight = false;
    }
}

[Serializable]
public class RuntimeButton : RuntimeDrawable {
    public string Text;
    public string OnClickNodeId;
    public Button ButtonPrefab;

    public override void Populate(Transform parent, IMainMenuInterface menuInterface) {
        Button button = GameObject.Instantiate(ButtonPrefab, parent);
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
        text.text = Text;
        button.onClick.AddListener(() => {
            if (!string.IsNullOrEmpty(OnClickNodeId)) {
                menuInterface.OnLoadNode(OnClickNodeId);
            }
        });
    }
}

[Serializable]
public class RuntimeText : RuntimeDrawable {
    public string Text;
    public bool Bold;
    public float FontSize;

    public override void Populate(Transform parent, IMainMenuInterface menuInterface) {
        TextMeshProUGUI text = new GameObject("RuntimeText").AddComponent<TextMeshProUGUI>();
        text.text = Text;
        text.fontSize = FontSize;
        text.fontStyle = Bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = Color.black;
        text.transform.SetParent(parent);
        text.transform.localPosition = Vector3.zero;
        text.transform.localScale = Vector3.one;
    }
}

[Serializable]
public class RuntimeImage : RuntimeDrawable {
    public Sprite Sprite;
    public int Width;
    public int Height;

    public override void Populate(Transform parent, IMainMenuInterface menuInterface) {
        Image image = new GameObject("RuntimeImage").AddComponent<Image>();
        image.sprite = Sprite;
        image.preserveAspect = true;
        image.transform.SetParent(parent);
        image.transform.localPosition = Vector3.zero;
        image.transform.localScale = Vector3.one;

        var layoutElement = image.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = Height;
        layoutElement.preferredWidth = Width;
    }
}

[Serializable]
public class RuntimeAnimatedImage : RuntimeDrawable {
    public FrameInfo[] Frames;
    public int Width;
    public int Height;

    public override void Populate(Transform parent, IMainMenuInterface menuInterface) {
        Image image = new GameObject("RuntimeAnimatedImage").AddComponent<Image>();
        image.preserveAspect = true;
        image.transform.SetParent(parent);
        image.transform.localPosition = Vector3.zero;
        image.transform.localScale = Vector3.one;

        var layoutElement = image.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = Height;
        layoutElement.preferredWidth = Width;

        _ = PlaySprites(image);
    }

    private async Task PlaySprites(Image image) {
        for (int i = 0; i < Frames.Length; i++) {
            var frame = Frames[i];
            image.sprite = frame.Sprite;
            if (i < Frames.Length - 1) {
                await Task.Delay(Mathf.RoundToInt(frame.Duration * 1000f));
            }
        }
    }

    [Serializable]
    public class FrameInfo {
        public Sprite Sprite;
        public float Duration;
    }
}

[Serializable]
public class RuntimeVuMeter : RuntimeDrawable {
    public VuMeter VuMeterPrefab;
    public int Width;
    public int Height;

    public override void Populate(Transform parent, IMainMenuInterface menuInterface) {
        VuMeter vuMeter = GameObject.Instantiate(VuMeterPrefab, parent);

        var layoutElement = vuMeter.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = Width;
        layoutElement.preferredHeight = Height;
    }
}

[Serializable]
public abstract class RuntimeActionNode : RuntimeNode {
    abstract public void Execute(IMainMenuInterface menuInterface);
}

[Serializable]
public class RuntimeCalibrateVoiceNode : RuntimeActionNode {
    public float CalibrateVoiceDuration;
    public string OnSuccessNodeId;
    public string OnFailNodeId;

    public override void Execute(IMainMenuInterface menuInterface) {
        EnsureOrAskForPermission(
            onGranted: () => {
                VoiceCalibration voiceCalibration = menuInterface.GetVoiceCalibration();
                var onCalibrationCompleted = new Action<float, float, bool>((aggressiveLevel, whisperLevel, detectedVoice) => {
                    SceneTransitionData.SetAggressiveLevel(aggressiveLevel);
                    SceneTransitionData.SetWhisperLevel(whisperLevel);
                    if (detectedVoice && !string.IsNullOrEmpty(OnSuccessNodeId)) {
                        menuInterface.OnLoadNode(OnSuccessNodeId);
                    } else if (!detectedVoice && !string.IsNullOrEmpty(OnFailNodeId)) {
                        menuInterface.OnLoadNode(OnFailNodeId);
                    }
                });
                voiceCalibration.StartCalibrateVoice(CalibrateVoiceDuration, onCalibrationCompleted);
            },
            onDenied: () => {
                // Not handled now
            }
        );
    }

    private void EnsureOrAskForPermission(Action onGranted, Action onDenied) {
        const string audioPermission = "android.permission.RECORD_AUDIO";
        bool hasUserAuthorizedPermission = UnityEngine.Android.Permission.HasUserAuthorizedPermission(audioPermission);
        if (!hasUserAuthorizedPermission) {
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            callbacks.PermissionDenied += permission => {
                onDenied();
            };
            callbacks.PermissionGranted += permission => {
                onGranted();
            };

            UnityEngine.Android.Permission.RequestUserPermission(audioPermission, callbacks);
        } else {
            onGranted();
        }
    }
}

[Serializable]
public class RuntimeTimerNode : RuntimeActionNode {
    public float Delay;
    public string OnFinishNodeId;

    public override void Execute(IMainMenuInterface menuInterface) {
        _ = ExecuteDelayed(menuInterface);
    }

    private async Task ExecuteDelayed(IMainMenuInterface menuInterface) {
        int delayMs = Mathf.Max(0, Mathf.RoundToInt(Delay * 1000f));
        if (delayMs > 0) {
            await Task.Delay(delayMs);
        }

        if (!string.IsNullOrEmpty(OnFinishNodeId)) {
            menuInterface.OnLoadNode(OnFinishNodeId);
        }
    }
}

[Serializable]
public class RuntimeLoadSceneNode : RuntimeNode {
    public string SceneName;
    public float FadeInDuration;
}

[Serializable]
public class MainMenuButton {
    public string Text;
    public string DestinationNodeId;
}