#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Deploy the Flask application to Azure App Service
.DESCRIPTION
    This script packages and deploys the application to the 'staging' deployment slot.
    Swap to production is done manually in the Azure Portal or with az cli tool.
.PARAMETER AppName
    The name of the Azure App Service (required)
.PARAMETER ResourceGroup
    The name of the Azure Resource Group (required)
.PARAMETER SlotName
    The deployment slot name (default: staging)
.PARAMETER ZipFile
    The name of the deployment zip file (default: deploy.zip)
.EXAMPLE
    .\deploy.ps1 -AppName "app-myapp" -ResourceGroup "rg-myapp"
#>

param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroup,

    [Parameter(Mandatory = $false)]
    [string]$SlotName = "staging",

    [Parameter(Mandatory = $false)]
    [string]$ZipFile = "deploy.zip"
)

Write-Host "🚀 Starting deployment to Azure App Service..." -ForegroundColor Cyan
Write-Host ""

# ========================================
# DETERMINE APP NAME
# ========================================

# Get the script directory and project root
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $ScriptDir
Set-Location $ProjectRoot

# Step 1: Clean up old deployment package
Write-Host "📦 Cleaning up old deployment package..." -ForegroundColor Yellow
if (Test-Path $ZipFile) {
    Remove-Item $ZipFile -Force
    Write-Host "   ✓ Removed old $ZipFile" -ForegroundColor Green
}

# Step 2: Create deployment package
# Copies src/*.py and requirements.txt to a temp folder so the zip has files at root level
Write-Host ""
Write-Host "📦 Creating deployment package..." -ForegroundColor Yellow
try {
    $TempDir = Join-Path $env:TEMP "deploy-$(Get-Random)"
    New-Item -ItemType Directory -Path $TempDir -Force | Out-Null
    Copy-Item -Path "src\*.py" -Destination $TempDir
    Copy-Item -Path "requirements.txt" -Destination $TempDir
    Compress-Archive -Path "$TempDir\*" -DestinationPath $ZipFile -Force
    Remove-Item $TempDir -Recurse -Force
    Write-Host "   ✓ Created $ZipFile" -ForegroundColor Green
} catch {
    Write-Host "   ✗ Failed to create deployment package: $_" -ForegroundColor Red
    if (Test-Path $TempDir) { Remove-Item $TempDir -Recurse -Force }
    exit 1
}

# Step 3: Get resource group
Write-Host ""
Write-Host "🔍 Getting resource group information..." -ForegroundColor Yellow

# Check if webapp exists
Write-Host "   📋 Using Resource Group: $ResourceGroup" -ForegroundColor Cyan

# Verify the app exists in this resource group
$appExists = az webapp show --name $AppName --resource-group $ResourceGroup --query id -o tsv 2>$null
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($appExists)) {
    Write-Host "   ✗ Error: App '$AppName' not found in resource group '$ResourceGroup'" -ForegroundColor Red
    Write-Host "   💡 Tip: Deploy infrastructure first with:" -ForegroundColor Yellow
    Write-Host "      cd infra; .\deploy-infra.ps1 -ApiKey 'your-key'" -ForegroundColor Cyan
    exit 1
}
Write-Host "   ✓ App Service found: $AppName" -ForegroundColor Green


# Step 4: Deploy to Azure
Write-Host ""

# Check if slot exists (Basic SKU doesn't support slots)
$slotExists = az webapp deployment slot list --name $AppName --resource-group $ResourceGroup --query "[?name=='$SlotName'].name" -o tsv 2>$null

if ([string]::IsNullOrWhiteSpace($slotExists)) {
    Write-Host "⚠️  Deployment slot '$SlotName' not available (Basic SKU doesn't support slots)" -ForegroundColor Yellow
    Write-Host "   Deploying directly to production slot instead..." -ForegroundColor Cyan
    $DeployToSlot = $false
} else {
    Write-Host "☁️  Deploying to Azure App Service slot '$SlotName'..." -ForegroundColor Yellow
    $DeployToSlot = $true
}

Write-Host "   This may take 1-2 minutes..." -ForegroundColor Cyan

try {
    if ($DeployToSlot) {
        # Deploy to slot
        $DeployOutput = az webapp deployment source config-zip `
            --resource-group $ResourceGroup `
            --name $AppName `
            --slot $SlotName `
            --src $ZipFile `
            --output json 2>&1
    } else {
        # Deploy to production (no slot)
        $DeployOutput = az webapp deployment source config-zip `
            --resource-group $ResourceGroup `
            --name $AppName `
            --src $ZipFile `
            --output json 2>&1
    }

    if ($LASTEXITCODE -ne 0) {
        throw "Deployment failed with exit code $LASTEXITCODE"
    }

    Write-Host "   ✓ Deployment completed successfully!" -ForegroundColor Green
    
    # Try to parse deployment result for additional info, but don't fail if it's not valid JSON
    try {
        $DeployResult = $DeployOutput | ConvertFrom-Json
        if ($DeployResult.id) {
            Write-Host "   Deployment ID: $($DeployResult.id)" -ForegroundColor Gray
        }
    } catch {
        # Ignore JSON parsing errors - deployment succeeded
    }
} catch {
    Write-Host "   ✗ Deployment failed: $_" -ForegroundColor Red
    exit 1
}

# Step 5: Wait for app to start
Write-Host ""
Write-Host "⏳ Waiting for application to start (30 seconds)..." -ForegroundColor Yellow
Start-Sleep -Seconds 30

# Step 6: Test health endpoint
Write-Host ""
Write-Host "🧪 Testing health endpoint..." -ForegroundColor Yellow

if ($DeployToSlot) {
    $HealthUrl = "https://$AppName-$SlotName.azurewebsites.net/health"
} else {
    $HealthUrl = "https://$AppName.azurewebsites.net/health"
}

try {
    $Response = Invoke-WebRequest -Uri $HealthUrl -Method Get -TimeoutSec 15 -ErrorAction Stop
    
    if ($Response.StatusCode -eq 200) {
        Write-Host "   ✓ Health check passed!" -ForegroundColor Green
        Write-Host "   Response: $($Response.Content)" -ForegroundColor Gray
    }
} catch {
    Write-Host "   ⚠️  Health check failed (app may still be starting): $($_.Exception.Message)" -ForegroundColor Yellow
    Write-Host "   You can check manually at: $HealthUrl" -ForegroundColor Cyan
}

# Step 7: Clean up deployment package
Write-Host ""
Write-Host "🧹 Cleaning up deployment package..." -ForegroundColor Yellow
if (Test-Path $ZipFile) {
    Remove-Item $ZipFile -Force
    Write-Host "   ✓ Removed $ZipFile" -ForegroundColor Green
}

# Step 8: Summary
Write-Host ""
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "✅ Deployment Complete!" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

if ($DeployToSlot) {
    Write-Host "🌐 Slot URL:        https://$AppName-$SlotName.azurewebsites.net" -ForegroundColor White
    Write-Host "🏥 Health Check:    https://$AppName-$SlotName.azurewebsites.net/health" -ForegroundColor White
    Write-Host "🌐 Production URL:  https://$AppName.azurewebsites.net" -ForegroundColor White
    Write-Host ""
    Write-Host "� Tip: To swap slots, use Azure Portal or run:" -ForegroundColor Yellow
    Write-Host "   az webapp deployment slot swap -g $ResourceGroup -n $AppName --slot $SlotName --target-slot production" -ForegroundColor Gray
} else {
    Write-Host "🌐 App URL:         https://$AppName.azurewebsites.net" -ForegroundColor White
    Write-Host "🏥 Health Check:    https://$AppName.azurewebsites.net/health" -ForegroundColor White
    Write-Host ""
    Write-Host "ℹ️  Note: Deployment slots not available with Basic SKU" -ForegroundColor Cyan
    Write-Host "   Upgrade to Standard (S1+) or Premium SKU for slot support" -ForegroundColor Gray
}

Write-Host ""
Write-Host "📊 Azure Portal:    https://portal.azure.com" -ForegroundColor White
Write-Host "📋 Logs:            https://$AppName.scm.azurewebsites.net/api/logs/docker" -ForegroundColor White
Write-Host ""
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
