# Infrastructure

Azure infrastructure definitions and deployment scripts for the Audio Transcription Service.

## Files

| File | Description |
|------|-------------|
| `main.bicep` | Bicep template defining all Azure resources |
| `main.parameters.json` | Parameter values for the Bicep deployment |
| `deploy-infra.ps1` | PowerShell script to deploy Azure infrastructure |
| `deploy-app.ps1` | PowerShell script to package and deploy the application code |

## Azure Resources Created

The Bicep template provisions:

| Resource | Naming Pattern | Purpose |
|----------|---------------|---------|
| Resource Group | `rg-<baseName>` | Logical container |
| App Service Plan | `asp-<baseName>` | Compute resources (Linux) |
| App Service | `app-<baseName>` | Hosts the Flask application |
| Deployment Slot | `staging` | Staging environment |
| Speech Service | `cog-speech-<baseName>` | Speech-to-text (S0) |
| OpenAI Service | `cog-openai-<baseName>` | GPT model for intent analysis (S0) |

All service keys and endpoints are automatically injected into App Service settings.

## Deployment

`main.parameters.json` is the single configuration source for infrastructure naming and settings.
In particular, `baseName` drives resource names and the resource group pattern (`rg-<baseName>`).

### 1. Deploy Infrastructure

```powershell
cd infra

# Review/edit main.parameters.json first (baseName, SKU, model, etc.)
.\deploy-infra.ps1 -ApiKey "your-api-key"
```

Parameters:
- `-ApiKey` — Required: API key for client authentication
- `-ParameterFile` — Optional path to a parameters file (default: `main.parameters.json`)
- `-WhatIf` — Optional: validation-only mode, no changes applied

### 2. Deploy Application Code

```powershell
.\deploy-app.ps1 -AppName <appservice-name> -ResourceGroup <resource-group-name>
```

The script packages `src/*.py` and `requirements.txt` into a zip and deploys it to the App Service (staging slot if available, otherwise production). If deployed to staging, make sure to promote the release to production when ready.

### 3. Swap to Production (Standard/Premium SKUs)
Either use this azure cli command:
```powershell
az webapp deployment slot swap `
    -g <resource-group-name> `
    -n <app-service-name> `
    --slot staging --target-slot production
```
or do it from the Azure portal.

## Configuration

Edit `main.parameters.json` to customize:

- `baseName` — Primary naming input. Derives:
    - Resource Group: `rg-<baseName>`
    - App Service Plan: `asp-<baseName>`
    - App Service: `app-<baseName>-<uniqueid>`
    - Speech Service: `cog-speech-<baseName>`
    - OpenAI Service: `cog-openai-<baseName>`
- `location` — Deployment region

- `appServiceSku` — `B1` (no slots), `S1`+ (with slots), `P0V3` (production)
- `openAiDeploymentName` / `openAiModelName` — GPT model to deploy

Note: This repo uses `main.parameters.json` for deployment configuration.

## Common Commands

```powershell
# List resources
az resource list -g <resource-group-name> --output table

# View app logs
az webapp log tail -n <appservice-name> -g <resource-group-name>

# View app settings
az webapp config appsettings list -n <app-service-name> -g <resource-group-name>
```
