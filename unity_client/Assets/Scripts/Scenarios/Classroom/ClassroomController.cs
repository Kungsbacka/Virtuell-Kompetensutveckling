using System.Collections.Generic;
using UnityEngine;

public class ClassroomController : ScenarioController, IAudioPathResolver {

    [SerializeField] private List<Animator> studentsToStartWriteIdle;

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
    }

    void OnDisable() {
        Broadcast.Unsubscribe("StartWrite", OnStartWrite);
    }

    private void OnStartWrite(string broadcastName) {
        if (studentsToStartWriteIdle != null) {
            foreach (var student in studentsToStartWriteIdle) {
                student.Play("Sitting_Working_idle");
            }
        }
    }
}
