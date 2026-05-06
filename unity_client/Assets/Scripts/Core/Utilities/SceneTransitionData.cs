using System;


/// <summary>
/// Static class for passing data between scenes.
/// This data persists until explicitly cleared or overwritten.
/// </summary>
public static class SceneTransitionData {

    private static float _aggressiveLevel;
    private static float _whisperLevel;
    private static float _fadeInDuration;

    public static void SetAggressiveLevel(float aggressiveLevel) {
        _aggressiveLevel = aggressiveLevel;
    }

    public static float GetAggressiveLevel() {
        return _aggressiveLevel;
    }

    public static void SetFadeInDuration(float fadeInDuration) {
        _fadeInDuration = fadeInDuration;
    }

    public static float GetFadeInDuration() {
        return _fadeInDuration;
    }

    public static void SetWhisperLevel(float whisperLevel) {
        _whisperLevel = whisperLevel;
    }

    public static float GetWhisperLevel() {
        return _whisperLevel;
    }
}


