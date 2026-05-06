using UnityEngine;
using UnityEngine.Playables;

public class AgentAudioAsset : PlayableAsset {
    public AudioClip audioClip;
    public float volume = 1f;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) {
        var playable = ScriptPlayable<AgentAudioBehaviour>.Create(graph);
        AgentAudioBehaviour behaviour = playable.GetBehaviour();
        behaviour.clip = audioClip;
        behaviour.volume = volume;
        return playable;
    }
}