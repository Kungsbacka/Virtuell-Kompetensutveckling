using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Factory class for creating common action types
/// </summary>
public static class ActionFactory {

    /// <summary>
    /// Create a agent action
    /// </summary>
    public static AgentAction CreateAgentAction(string agentName, AgentActionType actionType, string actionData = "", bool awaitCompletion = true) {
        return new AgentAction(agentName, actionType, actionData, awaitCompletion: awaitCompletion);
    }

    public static StopAgentSoundsAction CreateStopAgentSoundsAction() {
        return new StopAgentSoundsAction();
    }

    /// <summary>
    /// Create an ambient audio action
    /// </summary>
    public static AmbientAction CreateAmbientAction(string audioClipName, float volume = 1f, float fadeInDuration = 0f, bool loop = true, float delay = 0f) {
        return new AmbientAction(audioClipName, volume, fadeInDuration, loop, delay);
    }

    /// <summary>
    /// Create an audio action
    /// </summary>
    public static AudioAction CreateAudioAction(string audioClipName, float volume = 1f, float fadeInDuration = 0f, bool loop = false, float delay = 0f) {
        return new AudioAction(audioClipName, volume, fadeInDuration, loop, delay);
    }

    public static StopSoundAction CreateStopSoundAction(string audioClipName, float fadeOutDuration = 0f, float delay = 0f) {
        return new StopSoundAction(audioClipName, fadeOutDuration, delay);
    }

    public static SfxAction CreateSfxAction(string audioClipName, float volume = 1f, float fadeInDuration = 0f, float delay = 0f) {
        return new SfxAction(audioClipName, volume, fadeInDuration, delay);
    }

    /// <summary>
    /// Create a canvas fade action (FadeIn or FadeOut).
    /// </summary>
    public static FadeAction CreateFadeAction(bool fadeIn, float duration = 1f, bool awaitCompletion = false) {
        return new FadeAction(fadeIn, duration, awaitCompletion);
    }

    /// <summary>
    /// Create an animation action
    /// </summary>
    public static AnimationAction CreateAnimationAction(string targetName, string animationName, float delay = 0f, bool waitForCompletion = true) {
        return new AnimationAction(targetName, animationName, delay, waitForCompletion);
    }

    public static TimelineAction CreateTimelineAction(string timelineName, float delay = 0f) {
        return new TimelineAction(timelineName, delay);
    }

    public static TimelineAction CreateTimelineAction(PlayableDirector director, float delay = 0f) {
        return new TimelineAction(director, delay);
    }

    public static StopTimelinesAction CreateStopTimelinesAction() {
        return new StopTimelinesAction();
    }

    public static PauseAction CreatePauseAction(float duration) {
        return new PauseAction(duration);
    }

    /// <summary>
    /// Create a delay action
    /// </summary>
    public static DelayAction CreateDelayAction(float delay) {
        return new DelayAction(delay);
    }

    /// <summary>
    /// Create a parallel action that runs multiple actions simultaneously
    /// </summary>
    public static ParallelAction CreateParallelAction(params IActionable[] actions) {
        return new ParallelAction(actions);
    }

    /// <summary>
    /// Create a sequence action that runs multiple actions sequentially
    /// </summary>
    public static SequenceAction CreateSequenceAction(params IActionable[] actions) {
        return new SequenceAction(actions);
    }

}
