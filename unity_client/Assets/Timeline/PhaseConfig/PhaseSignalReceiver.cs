using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[RequireComponent(typeof(PlayableDirector))]
public class PhaseSignalReceiver : SignalReceiver {

    [SerializeField] private SignalAssets signalAssets;
    [SerializeField] private PhaseTriggersConfig phaseTriggersConfig;
    private PlayableDirector playableDirector;
    protected AgentManager agentManager;
    protected AudioManager audioManager;

    private readonly UnityEvent focus1Event = new();
    private readonly UnityEvent focus2Event = new();
    private readonly UnityEvent focus3Event = new();
    private readonly UnityEvent focus4Event = new();
    private readonly UnityEvent focus5Event = new();
    private readonly UnityEvent focus6Event = new();
    private readonly UnityEvent focus7Event = new();
    private readonly UnityEvent focus8Event = new();
    private readonly UnityEvent focus9Event = new();
    private readonly UnityEvent focus10Event = new();

    private readonly UnityEvent angryJaz000Event = new();
    private readonly UnityEvent angryJaz025Event = new();
    private readonly UnityEvent angryJaz050Event = new();
    private readonly UnityEvent angryJaz075Event = new();
    private readonly UnityEvent angryJaz100Event = new();


    private readonly UnityEvent angryTheo000Event = new();
    private readonly UnityEvent angryTheo025Event = new();
    private readonly UnityEvent angryTheo050Event = new();
    private readonly UnityEvent angryTheo075Event = new();
    private readonly UnityEvent angryTheo100Event = new();

    private readonly UnityEvent angryDante000Event = new();
    private readonly UnityEvent angryDante025Event = new();
    private readonly UnityEvent angryDante050Event = new();
    private readonly UnityEvent angryDante075Event = new();
    private readonly UnityEvent angryDante100Event = new();



    private void Awake() {
        agentManager = ServiceLocator.GetOrFind<AgentManager>();
        audioManager = ServiceLocator.GetOrFind<AudioManager>();

        playableDirector = GetComponent<PlayableDirector>();

        focus1Event.AddListener(Focus1);
        focus2Event.AddListener(Focus2);
        focus3Event.AddListener(Focus3);
        focus4Event.AddListener(Focus4);
        focus5Event.AddListener(Focus5);
        focus6Event.AddListener(Focus6);
        focus7Event.AddListener(Focus7);
        focus8Event.AddListener(Focus8);
        focus9Event.AddListener(Focus9);
        focus10Event.AddListener(Focus10);

        angryJaz000Event.AddListener(AngryJaz000);
        angryJaz025Event.AddListener(AngryJaz025);
        angryJaz050Event.AddListener(AngryJaz050);
        angryJaz075Event.AddListener(AngryJaz075);
        angryJaz100Event.AddListener(AngryJaz100);

        angryTheo000Event.AddListener(AngryTheo000);
        angryTheo025Event.AddListener(AngryTheo025);
        angryTheo050Event.AddListener(AngryTheo050);
        angryTheo075Event.AddListener(AngryTheo075);
        angryTheo100Event.AddListener(AngryTheo100);

        angryDante000Event.AddListener(AngryDante000);
        angryDante025Event.AddListener(AngryDante025);
        angryDante050Event.AddListener(AngryDante050);
        angryDante075Event.AddListener(AngryDante075);
        angryDante100Event.AddListener(AngryDante100);
    }

    private void OnDestroy() {
        focus1Event.RemoveListener(Focus1);
        focus2Event.RemoveListener(Focus2);
        focus3Event.RemoveListener(Focus3);
        focus4Event.RemoveListener(Focus4);
        focus5Event.RemoveListener(Focus5);
        focus6Event.RemoveListener(Focus6);
        focus7Event.RemoveListener(Focus7);
        focus8Event.RemoveListener(Focus8);
        focus9Event.RemoveListener(Focus9);
        focus10Event.RemoveListener(Focus10);

        angryJaz000Event.RemoveListener(AngryJaz000);
        angryJaz000Event.RemoveListener(AngryJaz025);
        angryJaz000Event.RemoveListener(AngryJaz050);
        angryJaz000Event.RemoveListener(AngryJaz075);
        angryJaz100Event.RemoveListener(AngryJaz100);

        angryTheo000Event.RemoveListener(AngryTheo000);
        angryTheo000Event.RemoveListener(AngryTheo025);
        angryTheo000Event.RemoveListener(AngryTheo050);
        angryTheo000Event.RemoveListener(AngryTheo075);
        angryTheo100Event.RemoveListener(AngryTheo100);

        angryDante000Event.RemoveListener(AngryDante000);
        angryDante000Event.RemoveListener(AngryDante025);
        angryDante000Event.RemoveListener(AngryDante050);
        angryDante000Event.RemoveListener(AngryDante075);
        angryDante100Event.RemoveListener(AngryDante100);

        playableDirector.stopped -= OnPlayableDirectorStopped;
    }

    private void Start() {
        AddReaction(signalAssets.Focus1, focus1Event);
        AddReaction(signalAssets.Focus2, focus2Event);
        AddReaction(signalAssets.Focus3, focus3Event);
        AddReaction(signalAssets.Focus4, focus4Event);
        AddReaction(signalAssets.Focus5, focus5Event);
        AddReaction(signalAssets.Focus6, focus6Event);
        AddReaction(signalAssets.Focus7, focus7Event);
        AddReaction(signalAssets.Focus8, focus8Event);
        AddReaction(signalAssets.Focus9, focus9Event);
        AddReaction(signalAssets.Focus10, focus10Event);

        AddReaction(signalAssets.AngryJaz000, angryJaz000Event);
        AddReaction(signalAssets.AngryJaz025, angryJaz025Event);
        AddReaction(signalAssets.AngryJaz050, angryJaz050Event);
        AddReaction(signalAssets.AngryJaz075, angryJaz075Event);
        AddReaction(signalAssets.AngryJaz100, angryJaz100Event);

        AddReaction(signalAssets.AngryTheo000, angryTheo000Event);
        AddReaction(signalAssets.AngryTheo025, angryTheo025Event);
        AddReaction(signalAssets.AngryTheo050, angryTheo050Event);
        AddReaction(signalAssets.AngryTheo075, angryTheo075Event);
        AddReaction(signalAssets.AngryTheo100, angryTheo100Event);

        AddReaction(signalAssets.AngryDante000, angryDante000Event);
        AddReaction(signalAssets.AngryDante025, angryDante025Event);
        AddReaction(signalAssets.AngryDante050, angryDante050Event);
        AddReaction(signalAssets.AngryDante075, angryDante075Event);
        AddReaction(signalAssets.AngryDante100, angryDante100Event);

        playableDirector.stopped += OnPlayableDirectorStopped;
    }

    public void Focus1() {
        SetFocusIndex(0);
    }
    public void Focus2() {
        SetFocusIndex(1);
    }
    public void Focus3() {
        SetFocusIndex(2);
    }
    public void Focus4() {
        SetFocusIndex(3);
    }
    public void Focus5() {
        SetFocusIndex(4);
    }
    public void Focus6() {
        SetFocusIndex(5);
    }
    public void Focus7() {
        SetFocusIndex(6);
    }
    public void Focus8() {
        SetFocusIndex(7);
    }
    public void Focus9() {
        SetFocusIndex(8);
    }
    public void Focus10() {
        SetFocusIndex(9);
    }

    public void AngryJaz000() {
        agentManager.GetAgent("Jazmine").SetEmotionAngryWeight(0f);
    }

    public void AngryJaz025() {
        agentManager.GetAgent("Jazmine").SetEmotionAngryWeight(0.25f);
    }

    public void AngryJaz050() {
        agentManager.GetAgent("Jazmine").SetEmotionAngryWeight(0.50f);
    }

    public void AngryJaz075() {
        agentManager.GetAgent("Jazmine").SetEmotionAngryWeight(0.75f);
    }

    public void AngryJaz100() {
        agentManager.GetAgent("Jazmine").SetEmotionAngryWeight(1f);
    }

    public void AngryTheo000() {
        agentManager.GetAgent("Theo").SetEmotionAngryWeight(0f);
    }

    public void AngryTheo025() {
        agentManager.GetAgent("Theo").SetEmotionAngryWeight(0.25f);
    }

    public void AngryTheo050() {
        agentManager.GetAgent("Theo").SetEmotionAngryWeight(0.50f);
    }

    public void AngryTheo075() {
        agentManager.GetAgent("Theo").SetEmotionAngryWeight(0.75f);
    }

    public void AngryTheo100() {
        agentManager.GetAgent("Theo").SetEmotionAngryWeight(1f);
    }




    public void AngryDante000() {
        agentManager.GetAgent("Dante").SetEmotionAngryWeight(0f);
    }

    public void AngryDante025() {
        agentManager.GetAgent("Dante").SetEmotionAngryWeight(0.25f);
    }

    public void AngryDante050() {
        agentManager.GetAgent("Dante").SetEmotionAngryWeight(0.50f);
    }

    public void AngryDante075() {
        agentManager.GetAgent("Dante").SetEmotionAngryWeight(0.75f);
    }

    public void AngryDante100() {
        agentManager.GetAgent("Dante").SetEmotionAngryWeight(1f);
    }

    public void SetFocusIndex(int index) {
        if (phaseTriggersConfig == null) {
            Debug.LogError("PhaseTriggersConfig is not set");
            return;
        }
        var focus = phaseTriggersConfig.GetFocus(index);
        GameObject focusObject = null;
        if (!string.IsNullOrEmpty(focus.focusPoint)) {
            focusObject = GameObject.Find(focus.focusPoint);
        }

        var agent = agentManager.GetAgent(focus.agentName);
        agent.SetFocus(focusObject, 0, focus.focusDuration, focus.focusWeight);
    }

    private void OnPlayableDirectorStopped(PlayableDirector director) {

    }
}