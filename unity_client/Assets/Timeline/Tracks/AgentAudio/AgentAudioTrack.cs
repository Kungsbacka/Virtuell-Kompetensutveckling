using UnityEngine.Timeline;

[TrackClipType(typeof(AgentAudioAsset))]
[TrackBindingType(typeof(BaseAgent))]
public class AgentAudioTrack : PlayableTrack {
    protected override void OnCreateClip(TimelineClip clip) {
        base.OnCreateClip(clip);
        clip.displayName = "Agent Audio";
    }
}
