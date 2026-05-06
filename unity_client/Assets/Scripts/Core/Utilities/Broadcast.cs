using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central broadcast/messaging system. Send named broadcasts from anywhere and subscribe to them.
/// </summary>
public static class Broadcast {
    private static readonly Dictionary<string, List<Action<string>>> Listeners = new();
    private static readonly List<Action<string>> AllListeners = new();

    /// <summary>
    /// Sends a broadcast with the given name. All registered listeners for this name are invoked,
    /// plus any listeners that subscribed to all broadcasts.
    /// </summary>
    /// <param name="broadcastName">Name of the broadcast (e.g. "ShowAlarmButton", "AlarmButtonPressed").</param>
    public static void Send(string broadcastName) {
        if (string.IsNullOrEmpty(broadcastName)) {
            Debug.LogWarning("Broadcast.Send: broadcastName is null or empty.");
            return;
        }

        void InvokeAll(List<Action<string>> list) {
            if (list == null || list.Count == 0) return;
            var copy = new List<Action<string>>(list);
            foreach (var handler in copy) {
                try {
                    handler?.Invoke(broadcastName);
                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
        }

        if (Listeners.TryGetValue(broadcastName, out var list)) {
            InvokeAll(list);
        }
        InvokeAll(AllListeners);
    }

    /// <summary>
    /// Subscribes to a broadcast by name. The callback is invoked when Send(broadcastName) is called.
    /// </summary>
    /// <param name="broadcastName">Name of the broadcast to listen for.</param>
    /// <param name="onBroadcast">Callback invoked with the broadcast name when the broadcast is sent.</param>
    public static void Subscribe(string broadcastName, Action<string> onBroadcast) {
        if (string.IsNullOrEmpty(broadcastName)) {
            Debug.LogWarning("Broadcast.Subscribe: broadcastName is null or empty.");
            return;
        }
        if (onBroadcast == null) {
            Debug.LogWarning("Broadcast.Subscribe: onBroadcast is null.");
            return;
        }

        if (!Listeners.TryGetValue(broadcastName, out var list)) {
            list = new List<Action<string>>();
            Listeners[broadcastName] = list;
        }
        if (!list.Contains(onBroadcast)) {
            list.Add(onBroadcast);
        }
    }

    /// <summary>
    /// Subscribes to every broadcast. The callback is invoked for any Send(broadcastName) with that name.
    /// </summary>
    /// <param name="onBroadcast">Callback invoked with the broadcast name whenever any broadcast is sent.</param>
    public static void SubscribeToAll(Action<string> onBroadcast) {
        if (onBroadcast == null) {
            Debug.LogWarning("Broadcast.SubscribeToAll: onBroadcast is null.");
            return;
        }
        if (!AllListeners.Contains(onBroadcast)) {
            AllListeners.Add(onBroadcast);
        }
    }

    /// <summary>
    /// Unsubscribes a previously registered listener.
    /// </summary>
    /// <param name="broadcastName">Name of the broadcast.</param>
    /// <param name="onBroadcast">The same callback that was passed to Subscribe.</param>
    public static void Unsubscribe(string broadcastName, Action<string> onBroadcast) {
        if (string.IsNullOrEmpty(broadcastName) || onBroadcast == null) return;
        if (Listeners.TryGetValue(broadcastName, out var list)) {
            list.Remove(onBroadcast);
            if (list.Count == 0) {
                Listeners.Remove(broadcastName);
            }
        }
    }

    /// <summary>
    /// Unsubscribes a listener that was registered with SubscribeToAll.
    /// </summary>
    /// <param name="onBroadcast">The same callback that was passed to SubscribeToAll.</param>
    public static void UnsubscribeFromAll(Action<string> onBroadcast) {
        if (onBroadcast == null) return;
        AllListeners.Remove(onBroadcast);
    }

    /// <summary>
    /// Removes all listeners for a specific broadcast name, or all listeners if name is null.
    /// </summary>
    /// <param name="broadcastName">Broadcast name to clear, or null to clear all (including SubscribeToAll).</param>
    public static void Clear(string broadcastName = null) {
        if (broadcastName == null) {
            Listeners.Clear();
            AllListeners.Clear();
            return;
        }
        Listeners.Remove(broadcastName);
    }
}
