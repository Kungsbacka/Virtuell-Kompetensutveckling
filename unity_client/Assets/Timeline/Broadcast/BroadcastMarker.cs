using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class BroadcastMarker : Marker, INotification {
    public string broadcastName;
    public PropertyName id => new();
}