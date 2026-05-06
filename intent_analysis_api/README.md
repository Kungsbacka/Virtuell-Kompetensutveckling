# Audio Transcription Service

Flask-based API that accepts audio files and returns transcriptions (Azure Speech Service) with intent analysis (Azure OpenAI).

## Project Structure

```
├── src/                        # Application source code
│   ├── app.py                  # Flask API with authentication
│   ├── process_speech_via_restapi.py  # Speech-to-text (Azure REST API)
│   └── process_intent.py       # Intent analysis (Azure OpenAI)
├── test/                       # Automated verification tests (pytest)
│   ├── conftest.py             # Shared pytest config and target selection
│   ├── test_api.py             # Shared API verification suite
│   └── run-tests.ps1           # PowerShell runner for target-based test execution
├── infra/                      # Infrastructure & deployment
│   ├── main.bicep              # Azure resource definitions
│   ├── main.parameters.json    # Deployment parameters
│   ├── deploy-infra.ps1        # Infrastructure deployment script
│   └── deploy-app.ps1          # Application deployment script
├── tools/                      # Utility scripts
│   └── generate_api_key.py     # API key generator
├── warmup_webjob/              # WebJob to keep Speech Service warm
│   ├── warmup.py               # Sends silent audio every 30 min
│   ├── settings.job            # Cron schedule
│   └── requirements.txt        # WebJob dependencies
├── .env.example                # Environment variable template
└── requirements.txt            # Application dependencies
```

Each directory contains its own `README.md` with detailed documentation.

## Quick Start

### Azure environments
This repository uses two Azure runtime environments:
- Staging: deploy new code here first for validation
- Production: live environment for real traffic


Application deployment targets staging when a slot exists, then is promoted to production by slot swap. 

### Prerequisites

- Python 3.11+
- Azure CLI (`az login`)
- Active Azure subscription with Contributor access

### 1. Deploy Infrastructure

```powershell
cd infra
.\deploy-infra.ps1 -ApiKey "your-api-key"
```

Naming and deployment settings are driven by `infra/main.parameters.json`.
`baseName` controls resource names and the resource group naming pattern (`rg-<baseName>`).

### 2. Deploy Application

```powershell
.\deploy-app.ps1 -AppName <appservice-name> -ResourceGroup <resource-group-name>
```

### 3. Test
Follow [Test README](./test/README.md) to test the deployed application.

## API Endpoints
Base url for pinging endpoints can be found in Azure portal after deploying infrastructure.
### Health Check

```
GET /health
```

No authentication required. Returns `{"status": "healthy"}`.

### Process Audio

```
POST /api/process
Headers: X-API-Key: <your-api-key>
Body: multipart/form-data
  - audio: <audio file (WAV)>
  - system_prompt: <prompt for intent analysis>
```

Returns:

```json
{
  "status": "success",
  "filename": "recording.wav",
  "transcription": "Vad är klockan?",
  "analysis": "time_request"
}
```

## Local Development

```bash
pip install -r requirements.txt
# Create .env with API_KEY, SPEECH_KEY, SPEECH_REGION, OPENAI_KEY, OPENAI_ENDPOINT, etc.
python src/app.py
```

## Environment Variables

| Variable | Description |
|----------|-------------|
| `API_KEY` | Client authentication key |
| `SPEECH_KEY` | Azure Speech Service key |
| `SPEECH_REGION` | Azure Speech Service region |
| `OPENAI_KEY` | Azure OpenAI key |
| `OPENAI_ENDPOINT` | Azure OpenAI endpoint |
| `OPENAI_DEPLOYMENT_NAME` | GPT model deployment name |
| `OPENAI_MODEL_NAME` | GPT model name |

In Azure, these are set automatically by the Bicep template. Locally, use a `.env` file.
