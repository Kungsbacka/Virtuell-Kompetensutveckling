using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class InGameDebugConsole : MonoBehaviour {
    private static InGameDebugConsole _instance;
    [SerializeField] private TextMeshProUGUI textLog;
    [SerializeField] private TextMeshProUGUI variablesField;

    private static string debugText = "";
    private static List<string> variablesOrder = new();
    private static Dictionary<string, string> variables = new();
    private static bool isVariablesDirty = false;

    private static InGameDebugConsole Instance {
        get {
            if (_instance == null) {
                _instance = ServiceLocator.GetOrFind<InGameDebugConsole>();
            }
            return _instance;
        }
    }

    private void Awake() {
        if (_instance == null) {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        } else if (_instance != this) {
            Destroy(gameObject);
        }
    }

    private void Start() {
        SetTextLog(debugText);
    }

    private void Update() {
        if (isVariablesDirty) {
            UpdateVariablesTextField();
            isVariablesDirty = false;
        }
    }

    public static void UpdateVariable(string variableName, string variableValue) {
        variables[variableName] = variableValue;
        isVariablesDirty = true;
    }

    public static void RegisterVariable(string variableName, string variableValue = "") {
        if (variablesOrder.Contains(variableName)) {
            return;
        }
        variablesOrder.Add(variableName);
        variables[variableName] = variableValue;
    }

    public static void Write(string message) {
        debugText = message + debugText;
        SetTextLog(debugText);
    }

    public static void WriteLine(string message) {
        debugText = message + "\n" + debugText;
        SetTextLog(debugText);
    }

    private static void SetTextLog(string text) {
        if (Instance != null && Instance.textLog != null) {
            Instance.textLog.text = text;
        }
    }

    private static void UpdateVariablesTextField() {
        if (Instance != null && Instance.variablesField != null) {
            var variablesText = new StringBuilder();
            foreach (var variable in variablesOrder) {
                variablesText.AppendLine($"{variable}: {variables[variable]}");
            }
            Instance.variablesField.text = variablesText.ToString();
        }
    }

    // public static void Clear() {
    //     debugText = "";
    //     variables.Clear();
    //     variablesOrder.Clear();
    //     isVariablesDirty = true;
    //     SetTextLog(debugText);
    // }

}
