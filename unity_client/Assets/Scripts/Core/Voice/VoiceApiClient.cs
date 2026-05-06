using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CandyCoded.env;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Client for sending voice audio to API for transcription and intent processing
/// </summary>
public class VoiceApiClient : MonoBehaviour {
    [SerializeField] private int requestTimeout = 10;
    private string apiUrl;
    private string apiKey;

    void Start() {
        env.TryParseEnvironmentVariable("API_URL", out apiUrl);
        env.TryParseEnvironmentVariable("API_KEY", out apiKey);
        if (string.IsNullOrEmpty(apiUrl) || string.IsNullOrEmpty(apiKey)) {
            Debug.LogError("API_URL or API_KEY is not set in .env file");
            return;
        }
    }

    /// <summary>
    /// Send audio clip to API for processing
    /// </summary>
    /// <param name="samples">Samples to send</param>
    /// <param name="sampleRate">Sample rate of the audio</param>
    /// <param name="channels">Channels of the audio</param>
    public async Task<ApiIntentData> SendAudio(string voiceSessionId, float[] samples, int sampleRate, int channels, string systemPrompt) {
        DateTime requestStartTime = DateTime.Now;

        // Convert samples to WAV bytes
        byte[] wavBytes = AudioClipToWav(samples, sampleRate, channels);
        if (wavBytes == null || wavBytes.Length == 0) {
            return null;
        }

        WWWForm form = new();
        form.AddBinaryData("audio", wavBytes, "audio.wav", "audio/wav");
        form.AddField("system_prompt", systemPrompt);

        using (UnityWebRequest request = UnityWebRequest.Post(apiUrl, form)) {
            request.SetRequestHeader("X-API-Key", apiKey);
            if (requestTimeout > 0) {
                request.timeout = requestTimeout;
            }

            await request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success) {
                TimeSpan requestDuration = DateTime.Now - requestStartTime;
                InGameDebugConsole.WriteLine($"Request duration: {requestDuration.TotalSeconds} seconds");
                Debug.Log($"Request duration: {requestDuration.TotalSeconds} seconds");

                ApiIntentData result = ProcessResponse(voiceSessionId, request.downloadHandler.text);
                return result;
            } else {
                Debug.LogError($"API request failed: {request.error}");
                InGameDebugConsole.WriteLine($"API request failed: {request.error}");
                return new ApiIntentData {
                    VoiceSessionId = voiceSessionId,
                    Transcription = string.Empty,
                    Intent = Intent.Irrelevant,
                    Names = Array.Empty<string>()
                };
            }
        }
    }

    private ApiIntentData ProcessResponse(string voiceSessionId, string jsonResponse) {
        try {
            // Parse JSON response - Unity's JsonUtility requires simple matching
            var response = JsonUtility.FromJson<ApiResponse>(jsonResponse);

            if (response != null) {
                string transcription = !string.IsNullOrEmpty(response.transcription) ? response.transcription.Trim() : "";
                string analysis = !string.IsNullOrEmpty(response.analysis) ? response.analysis.Trim() : "";
                var analysisData = JsonUtility.FromJson<AnalysisResult>(analysis);

                string intent = !string.IsNullOrEmpty(analysisData.intent) ? analysisData.intent
                    .Replace("[", "")
                    .Replace("]", "")
                    .Replace("*", "")
                    .Replace("\"", "")
                    .Replace("intention|", "")
                    .Replace("intent|", "")
                    .Replace("\n", "")
                    .Trim()
                    : Intent.Unknown;
                string[] names = analysisData.names != null ? analysisData.names.Select(n => n.Trim()).ToArray() : Array.Empty<string>();

                if (string.IsNullOrEmpty(transcription)) {
                    intent = Intent.Silence;
                }

                InGameDebugConsole.WriteLine($"Transcription: {transcription}");
                InGameDebugConsole.WriteLine($"Intent: {intent}. Names: {string.Join(", ", names)}");
                Debug.Log($"VoiceApiClient: Response: {jsonResponse}");
                Debug.Log($"VoiceApiClient: Transcription: {transcription}");
                Debug.Log($"VoiceApiClient: Intent: {intent}");
                Debug.Log($"VoiceApiClient: Names: {string.Join(", ", names)}");

                return new ApiIntentData {
                    VoiceSessionId = voiceSessionId,
                    Transcription = transcription,
                    Intent = intent,
                    Names = names,
                };
            } else {
                return null;
            }
        } catch (Exception ex) {
            Debug.LogError($"Error processing response: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Convert AudioClip to WAV format bytes
    /// </summary>
    private byte[] AudioClipToWav(float[] samples, int sampleRate, int channels) {
        // Convert float samples to 16-bit PCM
        byte[] pcmData = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++) {
            short sample = (short) (samples[i] * 32767f);
            pcmData[i * 2] = (byte) (sample & 0xff);
            pcmData[i * 2 + 1] = (byte) ((sample >> 8) & 0xff);
        }

        // Create WAV header
        int dataSize = pcmData.Length;
        int fileSize = 36 + dataSize;
        int bitsPerSample = 16;

        using (System.IO.MemoryStream stream = new()) {
            using (System.IO.BinaryWriter writer = new(stream)) {
                // RIFF header
                writer.Write(new char[] { 'R', 'I', 'F', 'F' });
                writer.Write(fileSize);
                writer.Write(new char[] { 'W', 'A', 'V', 'E' });

                // fmt chunk
                writer.Write(new char[] { 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short) 1);
                writer.Write((short) channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * channels * bitsPerSample / 8); // byte rate
                writer.Write((short) (channels * bitsPerSample / 8)); // block align
                writer.Write((short) bitsPerSample);

                // data chunk
                writer.Write(new char[] { 'd', 'a', 't', 'a' });
                writer.Write(dataSize);
                writer.Write(pcmData);
            }

            return stream.ToArray();
        }
    }

    /// <summary>
    /// Response structure from API
    /// </summary>
    [Serializable]
    private class ApiResponse {
        public string transcription = "";
        public string analysis = "";
    }

    [Serializable]
    private class AnalysisResult {
        public string intent = "";
        public List<string> names = new();
    }
}

[Serializable]
public class ApiIntentData {
    public string VoiceSessionId = "";
    public string Transcription = "";
    public string Intent = "";
    public string[] Names = Array.Empty<string>();
}
