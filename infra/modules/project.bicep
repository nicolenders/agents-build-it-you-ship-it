// The new project, its model, its telemetry and the right to deploy agents into it.
param foundryName string
param location string
param projectName string
param tags object
param createModelDeployment bool
param modelDeploymentName string
param model { name: string, version: string, sku: string, capacity: int }
param applicationInsightsName string
param applicationInsightsResourceGroup string
param deployerId string

resource foundry 'Microsoft.CognitiveServices/accounts@2025-06-01' existing = {
  name: foundryName
}

resource deployment 'Microsoft.CognitiveServices/accounts/deployments@2025-06-01' = if (createModelDeployment) {
  parent: foundry
  name: modelDeploymentName
  sku: { name: model.sku, capacity: model.capacity }
  properties: {
    model: { format: 'OpenAI', name: model.name, version: model.version }
  }
}

resource project 'Microsoft.CognitiveServices/accounts/projects@2025-06-01' = {
  parent: foundry
  name: projectName
  location: location
  tags: tags
  identity: { type: 'SystemAssigned' }
  properties: {
    displayName: projectName
    description: 'Software factory: twelve agents and the manager of the line'
  }
  // Foundry changes one child of a resource at a time.
  dependsOn: [deployment]
}

resource applicationInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: applicationInsightsName
  scope: resourceGroup(applicationInsightsResourceGroup)
}

resource telemetry 'Microsoft.CognitiveServices/accounts/projects/connections@2025-06-01' = {
  parent: project
  name: 'application-insights'
  properties: {
    category: 'AppInsights'
    target: applicationInsights.id
    authType: 'ApiKey'
    credentials: { key: applicationInsights.properties.ConnectionString }
    metadata: { ApiType: 'Azure', ResourceId: applicationInsights.id }
  }
}

// Owner of a subscription may create a project, but not an agent in it. That needs a role of Foundry.
// Foundry User: https://learn.microsoft.com/azure/foundry/concepts/rbac-foundry
var foundryUser = '53ca6127-db72-4b80-b1b0-d745d6d5456d'

resource deployerRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: project
  name: guid(project.id, deployerId, foundryUser)
  properties: {
    principalId: deployerId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', foundryUser)
  }
}

output id string = project.id
output principalId string = project.identity.principalId
output endpoint string = 'https://${foundry.properties.customSubDomainName}.services.ai.azure.com/api/projects/${projectName}'
