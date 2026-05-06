# Source Code

This directory contains the application source code for the Audio Transcription Service.

## Files

| File | Description |
|------|-------------|
| `app.py` | Flask web application with API key authentication, health check and audio processing endpoint |
| `process_speech_via_restapi.py` | Speech-to-text transcription using Azure Speech Service REST API (Fast Transcription) |
| `process_intent.py` | Intent analysis using Azure OpenAI (GPT-4.1-mini) |
| `generate_api_key.py` | Utility script to generate secure random API keys |

## Application Flow

1. Client sends an audio file + system prompt to `POST /api/process`
2. `app.py` validates the request and API key
3. Audio is transcribed via `process_speech_via_restapi.py` using Azure Speech Service
4. Transcribed text is analyzed via `process_intent.py` using Azure OpenAI
5. JSON response with transcription and analysis is returned

## Environment Variables

The application requires these environment variables (set automatically by the Bicep deployment):

| Variable | Description |
|----------|-------------|
| `API_KEY` | API key for client authentication |
| `SPEECH_KEY` | Azure Speech Service key |
| `SPEECH_REGION` | Azure Speech Service region |
| `OPENAI_KEY` | Azure OpenAI key |
| `OPENAI_ENDPOINT` | Azure OpenAI endpoint |
| `OPENAI_DEPLOYMENT_NAME` | OpenAI model deployment name |
| `OPENAI_MODEL_NAME` | OpenAI model name |

For local development, create a `.env` file in the project root with these variables.

## Running Locally

```bash
# From project root
pip install -r requirements.txt
python src/app.py
```

The server starts on `http://localhost:8080`.
