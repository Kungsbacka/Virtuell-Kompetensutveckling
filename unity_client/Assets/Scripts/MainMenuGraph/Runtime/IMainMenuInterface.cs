public interface IMainMenuInterface {
    void OnLoadNode(string nodeId);
    VoiceCalibration GetVoiceCalibration();
    RuntimeNode GetRuntimeNode(string nodeId);
}