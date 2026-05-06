from dotenv import load_dotenv
import requests
import io
import wave
import os

# Configuration
load_dotenv()
speech_key = os.getenv("SPEECH_KEY")
speech_region = os.getenv("SPEECH_REGION")
api_version = '2025-10-15'

if not all([speech_key, speech_region]):
    print("Environment variables missing (SPEECH_KEY or SPEECH_REGION).")
    exit(1)

# Endpoint URL
endpoint = f'https://{speech_region}.api.cognitive.microsoft.com/speechtotext/transcriptions:transcribe?api-version={api_version}'

# Create 1-second silent WAV in memory
duration_sec = 1
sample_rate = 16000
num_samples = duration_sec * sample_rate
silence = b'\x00\x00' * num_samples

wav_buffer = io.BytesIO()
with wave.open(wav_buffer, 'wb') as wf:
    wf.setnchannels(1)
    wf.setsampwidth(2)
    wf.setframerate(sample_rate)
    wf.writeframes(silence)

wav_data = wav_buffer.getvalue()

# Prepare request
headers = {"Ocp-Apim-Subscription-Key": speech_key}
definition = {"locales": ["sv-SE"], "profanityFilterMode": "None"}
files_payload = {
    'definition': (None, str(definition).replace("'", '"'), 'application/json'),
    'audio': ('warmup.wav', wav_data, 'audio/wav')
}

print(f"Sending warm-up request to {endpoint} every 30 minutes")
try:
    response = requests.post(endpoint, headers=headers, files=files_payload)
    
    print(f"Status: {response.status_code}")
    
    if response.status_code in [200, 201, 202]:
        print("[OK] Warm-up succeeded!")
    else:
        print(f"Error: {response.status_code} - {response.text}")

except Exception as e:
    print(f"Exception: {e}")
