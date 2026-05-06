// ========================================
// Audio Transcription Service
// Infrastructure as Code - Bicep Template
// ========================================
// This template creates all required Azure resources:
// - App Service Plan
// - App Service with deployment slot
// - Azure Speech Service (Cognitive Services)
// - Azure OpenAI Service
// All with proper configuration and app settings

// ========================================
// PARAMETERS
// ========================================

@description('Azure region for all resources')
param location string = resourceGroup().location

@description('Base name for resources')
@minLength(3)
@maxLength(15)
param baseName string

@description('App Service Plan SKU')
@allowed([
  'B1'
  'B2'
  'B3'
  'S1'
  'S2'
  'S3'
  'P1V2'
  'P2V2'
  'P3V2'
  'P0V3'
  'P1V3'
  'P2V3'
  'P3V3'
])
param appServiceSku string = 'P0V3'

@description('API Key for application authentication')
@secure()
param apiKey string

@description('Azure OpenAI deployment name for GPT model')
param openAiDeploymentName string

@description('Azure OpenAI model name')
param openAiModelName string

@description('Tags to apply to all resources')
param tags object = {
  Application: 'AudioTranscription'
  ManagedBy: 'Bicep'
}

// ========================================
// VARIABLES
// ========================================

// Generate unique resource names based on environment
var resourceSuffix = baseName
var appServicePlanName = 'asp-${resourceSuffix}'
var appServiceName = 'app-${resourceSuffix}-${uniqueString(resourceGroup().id)}'
var speechServiceName = 'cog-speech-${resourceSuffix}'
var foundryServiceName = 'aif-${resourceSuffix}'

// Deployment slot name
var deploymentSlotName = 'staging'

// Check if SKU supports deployment slots (Basic doesn't, Standard and Premium do)
var supportsSlots = !startsWith(appServiceSku, 'B')

// ========================================
// RESOURCES
// ========================================

// App Service Plan
resource appServicePlan 'Microsoft.Web/serverfarms@2023-01-01' = {
  name: appServicePlanName
  location: location
  tags: tags
  sku: {
    name: appServiceSku
  }
  kind: 'linux'
  properties: {
    reserved: true // Required for Linux
  }
}

// App Service (Main/Production Slot)
resource appService 'Microsoft.Web/sites@2023-01-01' = {
  name: appServiceName
  location: location
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'PYTHON|3.11'
      alwaysOn: true
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: [
        {
          name: 'SCM_DO_BUILD_DURING_DEPLOYMENT'
          value: 'true'
        }
        {
          name: 'ENABLE_ORYX_BUILD'
          value: 'true'
        }
        {
          name: 'API_KEY'
          value: apiKey
        }
        {
          name: 'SPEECH_KEY'
          value: speechService.listKeys().key1
        }
        {
          name: 'SPEECH_REGION'
          value: speechService.location
        }
        {
          name: 'SPEECH_ENDPOINT'
          value: speechService.properties.endpoint
        }
        {
          name: 'OPENAI_KEY'
          value: accounts_aif_name_resource.listKeys().key1
        }
        {
          name: 'OPENAI_ENDPOINT'
          value: accounts_aif_name_resource.properties.endpoint
        }
        {
          name: 'OPENAI_DEPLOYMENT_NAME'
          value: openAiDeploymentName
        }
        {
          name: 'OPENAI_MODEL_NAME'
          value: openAiModelName
        }
      ]
    }
  }
}

// Deployment Slot (for staging/testing before production swap)
// Note: Only available for Standard (S) and Premium (P) SKUs, not Basic (B)
resource appServiceSlot 'Microsoft.Web/sites/slots@2023-01-01' = if (supportsSlots) {
  name: deploymentSlotName
  parent: appService
  location: location
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'PYTHON|3.11'
      alwaysOn: true
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: [
        {
          name: 'SCM_DO_BUILD_DURING_DEPLOYMENT'
          value: 'true'
        }
        {
          name: 'ENABLE_ORYX_BUILD'
          value: 'true'
        }
        {
          name: 'API_KEY'
          value: apiKey
        }
        {
          name: 'SPEECH_KEY'
          value: speechService.listKeys().key1
        }
        {
          name: 'SPEECH_REGION'
          value: speechService.location
        }
        {
          name: 'SPEECH_ENDPOINT'
          value: speechService.properties.endpoint
        }
        {
          name: 'OPENAI_KEY'
          value: accounts_aif_name_resource.listKeys().key1
        }
        {
          name: 'OPENAI_ENDPOINT'
          value: accounts_aif_name_resource.properties.endpoint
        }
        {
          name: 'OPENAI_DEPLOYMENT_NAME'
          value: openAiDeploymentName
        }
        {
          name: 'OPENAI_MODEL_NAME'
          value: openAiModelName
        }
      ]
    }
  }
}

// Azure Speech Service (Cognitive Services)
resource speechService 'Microsoft.CognitiveServices/accounts@2023-05-01' = {
  name: speechServiceName
  location: location
  tags: tags
  sku: {
    name: 'S0'
  }
  kind: 'SpeechServices'
  properties: {
    customSubDomainName: speechServiceName
    publicNetworkAccess: 'Enabled'
    networkAcls: {
      defaultAction: 'Allow'
    }
  }
}

resource accounts_aif_name_resource 'Microsoft.CognitiveServices/accounts@2025-10-01-preview' = {
  name: foundryServiceName
  location: location
  sku: {
    name: 'S0'
  }
  kind: 'AIServices'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    apiProperties: {}
    customSubDomainName: foundryServiceName
    networkAcls: {
      defaultAction: 'Allow'
      virtualNetworkRules: []
      ipRules: []
    }
    allowProjectManagement: true
    defaultProject: 'proj-default'
    associatedProjects: [
      'proj-default'
    ]
    publicNetworkAccess: 'Enabled'
    storedCompletionsDisabled: false
  }
}

// Azure OpenAI Deployment (GPT Model)
// NOTE: This creates the model deployment within the OpenAI service
resource accounts_aif_deployment_gpt_4_1_mini 'Microsoft.CognitiveServices/accounts/deployments@2025-10-01-preview' = {
  parent: accounts_aif_name_resource
  name: openAiDeploymentName
  sku: {
    name: 'Standard'
    capacity: 50
  }
  properties: {
    model: {
      format: 'OpenAI'
      name: openAiModelName
      version: '2025-04-14'
    }
    versionUpgradeOption: 'OnceNewDefaultVersionAvailable'
    currentCapacity: 50
    raiPolicyName: 'Microsoft.DefaultV2'
    deploymentState: 'Running'
  }
}

// ========================================
// OUTPUTS
// ========================================

@description('Resource Group Name')
output resourceGroupName string = resourceGroup().name

@description('App Service Plan Name')
output appServicePlanName string = appServicePlan.name

@description('App Service Name')
output appServiceName string = appService.name

@description('App Service URL (Production)')
output appServiceUrl string = 'https://${appService.properties.defaultHostName}'

@description('App Service Slot URL (Main/Staging)')
output appServiceSlotUrl string = supportsSlots ? 'https://${appService.name}-${deploymentSlotName}.azurewebsites.net' : 'Not available (Basic SKU does not support slots)'

@description('Speech Service Name')
output speechServiceName string = speechService.name

@description('Speech Service Endpoint')
output speechServiceEndpoint string = speechService.properties.endpoint

@description('Microsoft Foundry Name')
output openAiServiceName string = accounts_aif_name_resource.name

@description('OpenAI Service Endpoint')
output openAiServiceEndpoint string = accounts_aif_name_resource.properties.endpoint

@description('OpenAI Deployment Name')
output openAiDeploymentName string = accounts_aif_deployment_gpt_4_1_mini.name

@description('Location')
output locationOutput string = location
