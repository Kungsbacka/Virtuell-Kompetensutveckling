# Tests

Automated pytest suite for verifying the Audio Transcription Service API across local, staging, and production targets.

## Files

| File | Description |
|------|-------------|
| `conftest.py` | Shared pytest configuration, fixtures, and target selection |
| `test_api.py` | Main API verification suite used for every environment |
| `run-tests.ps1` | PowerShell wrapper for running the suite with environment flags |

## Prerequisites

- Python 3.11+ with dependencies installed (`pip install -r requirements.txt`)
- A `.env` file in the project root with `API_KEY` set (see `.env.example`)
- For remote environments, set `STAGING_API_BASE_URL` and/or `PRODUCTION_API_BASE_URL` in `.env`
- A test audio file placed in this directory as `test_audio.wav`
  - Format: WAV, 16 kHz sample rate, 16-bit, mono
  - Language: Swedish (sv-SE)
  - Duration: a few seconds is sufficient
- For local tests: the application running locally (`python src/app.py`)
- For staging or production tests: the application deployed to Azure

## Running Tests

```bash
# Verify local instance
pytest test/test_api.py -v --target=local

# Verify staging deployment
pytest test/test_api.py -v --target=staging

# Verify production deployment
pytest test/test_api.py -v --target=production

# Override the target URL explicitly
pytest test/test_api.py -v --target=production --base-url=https://your-app.azurewebsites.net
```

## PowerShell Runner

```powershell
# Local
.\test\run-tests.ps1 -Target local -Verbose

# Staging
.\test\run-tests.ps1 -Target staging -Verbose

# Production with explicit URL override
.\test\run-tests.ps1 -Target production -BaseUrl https://your-app.azurewebsites.net -Verbose
```

## Test Coverage

The shared suite verifies:

- **Health check** (`GET /health`) — no authentication required
- **Audio upload with API key and system prompt** — full end-to-end flow
- **Audio upload without system prompt** — expects `400` error
- **Audio upload without API key** — expects `401` error
- **Audio upload with invalid API key** — expects `403` error
- **Audio upload without audio** — expects `400` error
- **Unknown endpoint** — expects `404` error
