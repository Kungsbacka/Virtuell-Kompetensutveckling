using UnityEngine.Playables;
using UnityEngine.Timeline;

public class TimelineBroadcaster : SignalReceiver, INotificationReceiver {
    public new void OnNotify(Playable origin, INotification notification, object context) {
        if (notification is BroadcastMarker marker) {
            Broadcast.Send(marker.broadcastName.Trim());
        }
    }
}