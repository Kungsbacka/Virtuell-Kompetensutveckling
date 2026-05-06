from dotenv import load_dotenv
import os
import time
import requests
import json
import io

# Create a session for connection pooling
session = requests.Session()

def main():
    try:
        load_dotenv()
        speech_key = os.getenv("SPEECH_KEY")
        speech_region = os.getenv("SPEECH_REGION")

        current_dir = os.getcwd()
        audioFile = current_dir + '/time.wav'

        transcribe_audio_file(speech_key, speech_region, audioFile)

    except Exception as ex:
        print(ex)


def transcribe_audio_file(speech_api_key, speech_region, audioFile):
    """
    Transcribe an audio file using Azure Speech Service REST API
    Accepts either a file path (string) or file-like object (BytesIO)
    Returns a dictionary with transcription results
    """
    start_time = time.time()
    api_version = '2025-10-15'  
    endpoint = f'https://{speech_region}.api.cognitive.microsoft.com/speechtotext/transcriptions:transcribe?api-version={api_version}'
    # Prepare headers
    headers = {
        'Accept': 'application/json',
        'Ocp-Apim-Subscription-Key': speech_api_key
    }

    # Prepare the definition payload (optimized - no unnecessary fields)
    definition = {
        "locales": ["sv-SE"],
        "profanityFilterMode": "None"
    }

    # Handle both file paths and file-like objects
    audio_file_obj = None
    should_close = False
    
    try:
        if isinstance(audioFile, str):
            # File path provided - open it
            audio_file_obj = open(audioFile, 'rb')
            should_close = True
        elif isinstance(audioFile, (io.BytesIO, io.BufferedReader)):
            # File-like object provided - use directly
            audio_file_obj = audioFile
            audio_file_obj.seek(0)  # Ensure we're at the start
        else:
            # Assume it's a werkzeug FileStorage object
            audio_file_obj = audioFile
            if hasattr(audioFile, 'seek'):
                audioFile.seek(0)

        # Prepare multipart form data
        files = {
            'audio': ('audio.wav', audio_file_obj, 'audio/wav'),
            'definition': (None, json.dumps(definition), 'application/json')
        }

        # Use session for connection pooling
        recognition_start = time.time()
        response = session.post(endpoint, headers=headers, files=files, timeout=30)
        recognition_time = time.time() - recognition_start
        
        result = {
            'success': False,
            'text': '',
            'recognition_time': recognition_time,
            'status_code': response.status_code
        }
        
        if response.status_code == 200:
            response_data = response.json()
            
            # Extract transcription text from the response
            if 'combinedPhrases' in response_data and len(response_data['combinedPhrases']) > 0:
                result['success'] = True
                result['text'] = response_data['combinedPhrases'][0].get('text', '')
            
            result['full_response'] = response_data
        else:
            # Parse error response to extract code and message
            try:
                error_data = response.json()
                error_code = error_data.get('code', 'Unknown')
                error_message = error_data.get('message', response.text)
                result['error'] = f"HTTP {response.status_code} - {error_code}: {error_message}"
            except:
                # If response is not JSON, use raw text
                result['error'] = f"HTTP {response.status_code}: {response.text}"
        
        result['total_time'] = time.time() - start_time
        return result
        
    except Exception as e:
        return {
            'success': False,
            'error': str(e),
            'total_time': time.time() - start_time
        }
    finally:
        # Only close if we opened the file
        if should_close and audio_file_obj:
            audio_file_obj.close()

if __name__ == "__main__":
    main()
