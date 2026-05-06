#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Deploy Azure infrastructure using Bicep
.DESCRIPTION
    This script deploys all required Azure resources for the Audio Transcription service
    including Resource Group, App Service, Speech Service, and OpenAI Service.
.PARAMETER ApiKey
    API key for application authentication (if not using Key Vault)
.PARAMETER ParameterFile
    Path to Bicep parameters file (default: .\main.parameters.json)
.PARAMETER SubscriptionId
    Azure subscription ID (optional - uses current subscription if not specified)
.PARAMETER WhatIf
    Perform a validation-only deployment (no actual changes)
.EXAMPLE
    .\deploy-infra.ps1 -ApiKey "your-api-key-here"
.EXAMPLE
    .\deploy-infra.ps1 -WhatIf
#>

param(
    [Parameter(Mandatory = $false)]
    [string]$ApiKey,

    [Parameter(Mandatory = $false)]
    [string]$ParameterFile,

    [Parameter(Mandatory = $false)]
    [string]$SubscriptionId,

    [Parameter(Mandatory = $false)]
    [switch]$WhatIf
)

# ========================================
# CONFIGURATION
# ========================================

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ScriptDir

# Resolve parameter file path
$DefaultParameterFile = Join-Path $ScriptDir "main.parameters.json"
if (-not $ParameterFile) {
    $ParameterFile = $DefaultParameterFile
} elseif (-not [System.IO.Path]::IsPathRooted($ParameterFile)) {
    $ParameterFile = Join-Path $ScriptDir $ParameterFile
}

if (-not (Test-Path $ParameterFile)) {
    Write-Host "" 
    Write-Host "Error: Parameter file not found: $ParameterFile" -ForegroundColor Red
    exit 1
}

$paramContent = Get-Content $ParameterFile -Raw | ConvertFrom-Json

function Get-TemplateParameterValue {
    param(
        [Parameter(Mandatory = $true)]
        [object]$ParametersObject,

        [Parameter(Mandatory = $true)]
        [string]$ParameterName
    )

    if (-not $ParametersObject) {
        return $null
    }

    $parameter = $ParametersObject.$ParameterName
    if (-not $parameter) {
        return $null
    }

    if ($parameter.PSObject.Properties.Name -contains 'value') {
        return $parameter.value
    }

    return $null
}

# Resource naming and location are driven by the parameter file.
$BaseName = Get-TemplateParameterValue -ParametersObject $paramContent.parameters -ParameterName 'baseName'
if ([string]::IsNullOrWhiteSpace($BaseName)) {
    Write-Host "Error: 'baseName' parameter is required in the parameter file" -ForegroundColor Red
    exit 1
}

$Location = Get-TemplateParameterValue -ParametersObject $paramContent.parameters -ParameterName 'location'

if ([string]::IsNullOrWhiteSpace($Location)) {
    $Location = "swedencentral"
}

$ResourceGroupName = "rg-$BaseName"
$DeploymentName = "deploy-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
$BicepFile = Join-Path $ScriptDir "main.bicep"

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║        Azure Infrastructure Deployment - Bicep                 ║" -ForegroundColor Cyan
Write-Host "║              Audio Transcription Service                       ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# ========================================
# PRE-FLIGHT CHECKS
# ========================================

Write-Host "📋 Pre-flight Checks" -ForegroundColor Yellow
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Gray

# Check if Azure CLI is installed
Write-Host "   ⚙️  Checking Azure CLI..." -NoNewline
try {
    $azVersion = az version --query '\"azure-cli\"' -o tsv 2>$null
    if ($LASTEXITCODE -eq 0) {
        Write-Host " ✓ ($azVersion)" -ForegroundColor Green
    } else {
        throw "Azure CLI not found"
    }
} catch {
    Write-Host " ✗" -ForegroundColor Red
    Write-Host ""
    Write-Host "   Error: Azure CLI is not installed or not in PATH" -ForegroundColor Red
    Write-Host "   Install from: https://docs.microsoft.com/cli/azure/install-azure-cli" -ForegroundColor Yellow
    exit 1
}

# Check if logged in
Write-Host "   🔐 Checking Azure login..." -NoNewline
try {
    $account = az account show 2>$null | ConvertFrom-Json
    if ($LASTEXITCODE -eq 0 -and $account) {
        Write-Host " ✓ ($($account.user.name))" -ForegroundColor Green
    } else {
        throw "Not logged in"
    }
} catch {
    Write-Host " ✗" -ForegroundColor Red
    Write-Host ""
    Write-Host "   Error: Not logged in to Azure" -ForegroundColor Red
    Write-Host "   Please run: az login" -ForegroundColor Yellow
    exit 1
}

# Set subscription if provided
if ($SubscriptionId) {
    Write-Host "   📌 Setting subscription..." -NoNewline
    az account set --subscription $SubscriptionId 2>$null
    if ($LASTEXITCODE -eq 0) {
        Write-Host " ✓ ($SubscriptionId)" -ForegroundColor Green
    } else {
        Write-Host " ✗" -ForegroundColor Red
        Write-Host ""
        Write-Host "   Error: Could not set subscription $SubscriptionId" -ForegroundColor Red
        exit 1
    }
}

# Get current subscription
$currentSub = az account show 2>$null | ConvertFrom-Json
Write-Host "   📋 Current subscription: $($currentSub.name) ($($currentSub.id))" -ForegroundColor Cyan

# Check if Bicep file exists
Write-Host "   📄 Checking Bicep template..." -NoNewline
if (Test-Path $BicepFile) {
    Write-Host " ✓" -ForegroundColor Green
} else {
    Write-Host " ✗" -ForegroundColor Red
    Write-Host ""
    Write-Host "   Error: Bicep file not found: $BicepFile" -ForegroundColor Red
    exit 1
}

# Check if parameter file exists
Write-Host "   📄 Checking parameter file..." -NoNewline
if (Test-Path $ParameterFile) {
    Write-Host " ✓" -ForegroundColor Green
} else {
    Write-Host " ✗" -ForegroundColor Red
    Write-Host ""
    Write-Host "   Error: Parameter file not found: $ParameterFile" -ForegroundColor Red
    exit 1
}

Write-Host ""

# ========================================
# DEPLOYMENT CONFIGURATION
# ========================================

Write-Host "📦 Deployment Configuration" -ForegroundColor Yellow
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Gray
Write-Host "   Resource Group:    $ResourceGroupName" -ForegroundColor White
Write-Host "   Location:          $Location" -ForegroundColor White
Write-Host "   Deployment Name:   $DeploymentName" -ForegroundColor White
Write-Host "   Parameter File:    $(Split-Path -Leaf $ParameterFile)" -ForegroundColor White
Write-Host "   Mode:              $(if ($WhatIf) { 'Validation Only (What-If)' } else { 'Full Deployment' })" -ForegroundColor White
Write-Host ""

# ========================================
# API KEY HANDLING
# ========================================

# Check if API key is needed (not using Key Vault reference in parameter file)
$hasKeyVaultRef = $paramContent.parameters.apiKey.PSObject.Properties.Name -contains 'reference'

if (-not $hasKeyVaultRef -and -not $ApiKey) {
    Write-Host "⚠️  API Key Required" -ForegroundColor Yellow
    Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Gray
    Write-Host "   The parameter file does not use Key Vault reference." -ForegroundColor Yellow
    Write-Host "   Please provide an API key using -ApiKey parameter." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "   Example: .\deploy-infra.ps1 -ApiKey 'your-key'" -ForegroundColor Cyan
    Write-Host ""
    exit 1
}

# ========================================
# CREATE RESOURCE GROUP
# ========================================

Write-Host "🏗️  Resource Group" -ForegroundColor Yellow
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Gray

Write-Host "   Checking if resource group exists..." -NoNewline
$rgExists = az group exists --name $ResourceGroupName 2>$null
if ($rgExists -eq "true") {
    Write-Host " ✓ (already exists)" -ForegroundColor Green
} else {
    Write-Host " ✗ (does not exist)" -ForegroundColor Yellow
    if (-not $WhatIf) {
        Write-Host "   Creating resource group..." -NoNewline
        az group create --name $ResourceGroupName --location $Location --output none 2>$null
        if ($LASTEXITCODE -eq 0) {
            Write-Host " ✓" -ForegroundColor Green
        } else {
            Write-Host " ✗" -ForegroundColor Red
            Write-Host ""
            Write-Host "   Error: Failed to create resource group" -ForegroundColor Red
            exit 1
        }
    }
}

Write-Host ""

# ========================================
# DEPLOY BICEP TEMPLATE
# ========================================

Write-Host "🚀 Deploying Infrastructure" -ForegroundColor Yellow
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Gray

# Build deployment command
$deployCmd = @(
    "deployment", "group", "create"
    "--resource-group", $ResourceGroupName
    "--name", $DeploymentName
    "--template-file", $BicepFile
    "--parameters", $ParameterFile
)

# Add API key parameter if provided (overrides parameter file)
if ($ApiKey) {
    $deployCmd += "--parameters"
    $deployCmd += "apiKey=$ApiKey"
}

# Add what-if flag if requested
if ($WhatIf) {
    $deployCmd += "--what-if"
}

Write-Host "   Starting deployment..." -ForegroundColor Cyan
Write-Host ""

try {
    # Execute deployment
    az @deployCmd

    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "   ✓ Deployment completed successfully!" -ForegroundColor Green
    } else {
        Write-Host ""
        Write-Host "   ✗ Deployment failed!" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host ""
    Write-Host "   ✗ Deployment error: $_" -ForegroundColor Red
    exit 1
}

# ========================================
# GET DEPLOYMENT OUTPUTS (if not WhatIf)
# ========================================

if (-not $WhatIf) {
    Write-Host ""
    Write-Host "📊 Deployment Outputs" -ForegroundColor Yellow
    Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Gray

    try {
        $outputs = az deployment group show `
            --resource-group $ResourceGroupName `
            --name $DeploymentName `
            --query 'properties.outputs' `
            -o json | ConvertFrom-Json

        if ($outputs) {
            Write-Host "   🌐 App Service (Production): $($outputs.appServiceUrl.value)" -ForegroundColor Cyan
            Write-Host "   🌐 App Service (Staging Slot):  $($outputs.appServiceSlotUrl.value)" -ForegroundColor Cyan
            Write-Host "   🎤 Speech Service:            $($outputs.speechServiceName.value)" -ForegroundColor Cyan
            Write-Host "   🤖 OpenAI Service:            $($outputs.openAiServiceName.value)" -ForegroundColor Cyan
            Write-Host "   📍 Location:                  $($outputs.locationOutput.value)" -ForegroundColor Cyan
        }
    } catch {
        Write-Host "   ⚠️  Could not retrieve deployment outputs" -ForegroundColor Yellow
    }
}

# ========================================
# SUMMARY
# ========================================

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║                   Deployment Complete! ✓                       ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

if (-not $WhatIf) {
    Write-Host "Next Steps:" -ForegroundColor Yellow
    Write-Host "   1. Deploy application code using: .\deploy-app.ps1" -ForegroundColor White
    Write-Host "   2. Test the health endpoint" -ForegroundColor White
    Write-Host "   3. Swap deployment slots when ready" -ForegroundColor White
}
