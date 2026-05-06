using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CameraZoneChecker : MonoBehaviour {

    private readonly HashSet<SceneZone> activeZones = new();
    private readonly HashSet<Action<SceneZone, bool, HashSet<SceneZone>>> zonePresenceChangedSubscriptions = new();

    private void OnTriggerEnter(Collider other) {
        if (other.TryGetComponent<SceneZone>(out var zone)) {
            activeZones.Add(zone);

            foreach (var callback in zonePresenceChangedSubscriptions) {
                callback?.Invoke(zone, true, activeZones.ToHashSet());
            }
        }
    }

    private void OnTriggerExit(Collider other) {
        if (other.TryGetComponent<SceneZone>(out var zone)) {
            activeZones.Remove(zone);

            foreach (var callback in zonePresenceChangedSubscriptions) {
                callback?.Invoke(zone, false, activeZones.ToHashSet());
            }
        }
    }

    public IReadOnlyCollection<SceneZone> CurrentPresenceZones() {
        return activeZones;
    }

    public void AddZonePresenceSubscription(Action<SceneZone, bool, HashSet<SceneZone>> onZonePresenceChanged) {
        if (onZonePresenceChanged == null) {
            Debug.LogWarning("CameraZoneChecker: Cannot subscribe with null callback.");
            return;
        }

        zonePresenceChangedSubscriptions.Add(onZonePresenceChanged);

        foreach (var zone in activeZones) {
            onZonePresenceChanged?.Invoke(zone, true, activeZones.ToHashSet());
        }
    }

    public void RemoveZonePresenceSubscription(Action<SceneZone, bool, HashSet<SceneZone>> onZonePresenceChanged) {
        if (onZonePresenceChanged == null) {
            Debug.LogWarning("CameraZoneChecker: Cannot unsubscribe with null callback.");
            return;
        }

        zonePresenceChangedSubscriptions.Remove(onZonePresenceChanged);
    }
    [ContextMenu("Print Current Presence Zones Names")]
    public void DebugPrintCurrentPresenceZonesNames() {
        Debug.Log($"Current Presence Zones Count: {activeZones.Count}");
        foreach (var zone in activeZones) {
            Debug.Log($"Zone: {zone.ZoneName}");
        }
    }

}