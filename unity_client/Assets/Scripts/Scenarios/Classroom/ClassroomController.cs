using System.Collections.Generic;
using UnityEngine;

public class ClassroomController : ScenarioController, IAudioPathResolver {

    [SerializeField] private List<Animator> studentsToStartWriteIdle;

    [Header("Theo Hotspot")]
    [SerializeField] private Material defaultHotspotMaterial;
    [SerializeField] private Material theoHotspotHighlightMaterial;
    [SerializeField] private MeshRenderer theoHotspotRing;

    protected override void Awake() {
        base.Awake();
        InGameDebugConsole.RegisterVariable("Beat", "?");
        InGameDebugConsole.RegisterVariable("BeatTimer", "?");
        InGameDebugConsole.RegisterVariable("BarkTimer", "?");
        InGameDebugConsole.RegisterVariable("Dante", "?");
        InGameDebugConsole.RegisterVariable("Jazmine", "?");
        InGameDebugConsole.RegisterVariable("Theo", "?");
    }

    void OnEnable() {
        Broadcast.Subscribe("StartWrite", OnStartWrite);
        Broadcast.Subscribe("TheoBeatStart", OnTheoBeatStart);
        Broadcast.Subscribe("TheoBeatEnd", OnTheoBeatEnd);
    }

    void OnDisable() {
        Broadcast.Unsubscribe("StartWrite", OnStartWrite);
        Broadcast.Unsubscribe("TheoBeatStart", OnTheoBeatStart);
        Broadcast.Unsubscribe("TheoBeatEnd", OnTheoBeatEnd);
    }

    private void OnStartWrite(string broadcastName) {
        if (studentsToStartWriteIdle != null) {
            foreach (var student in studentsToStartWriteIdle) {
                student.Play("Sitting_Working_idle");
            }
        }
    }

    private void OnTheoBeatStart(string broadcastName) {
        if (theoHotspotRing != null && theoHotspotHighlightMaterial != null) {
            theoHotspotRing.material = theoHotspotHighlightMaterial;
        }
    }

    private void OnTheoBeatEnd(string broadcastName) {
        if (theoHotspotRing != null && defaultHotspotMaterial != null) {
            theoHotspotRing.material = defaultHotspotMaterial;
        }
    }
}
