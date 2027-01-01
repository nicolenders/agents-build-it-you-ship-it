// Everything in Azure that the factory needs. The command `factory deploy` fills in the parameters.
// The Foundry project is always new. The Foundry resource and the model can already exist.
targetScope = 'resourceGroup'

@description('Region of everything that is created.')
param location string = resourceGroup().location

@description('Name of the Foundry resource.')
@minLength(2)
@maxLength(64)
param foundryName string

@description('Resource group of the Foundry resource. It can be another one if the resource exists.')
param foundryResourceGroup string = resourceGroup().name

@description('Region of the Foundry resource. The project has to be in the same one.')
param foundryLocation string = location

@description('False uses the Foundry resource that exists and changes none of its settings.')
param createFoundry bool

@description('Name of the new Foundry project.')
@minLength(2)
@maxLength(64)
param projectName string

@description('Name of the model deployment that the agents use.')
param modelDeploymentName string

@description('False uses a model deployment that exists.')
param createModelDeployment bool

@description('Only for a new model deployment.')
param model { name: string, version: string, sku: string, capacity: int }

@description('Creates a Key Vault for the fallback sign-in, see docs/SIGN-IN.md.')
param createKeyVault bool = false

var suffix = uniqueString(subscription().subscriptionId, resourceGroup().id, foundryName, projectName)
var tags = { application: 'software-factory', project: projectName }

module foundry 'modules/foundry.bicep' = if (createFoundry) {
  scope: resourceGroup(foundryResourceGroup)
  params: { name: foundryName, location: foundryLocation, tags: tags }
}

module monitoring 'modules/monitoring.bicep' = {
  params: { suffix: suffix, location: location, tags: tags }
}

module project 'modules/project.bicep' = {
  scope: resourceGroup(foundryResourceGroup)
  dependsOn: [foundry]
  params: {
    foundryName: foundryName
    location: foundryLocation
    projectName: projectName
    tags: tags
    createModelDeployment: createModelDeployment
    modelDeploymentName: modelDeploymentName
    model: model
    applicationInsightsName: monitoring.outputs.applicationInsightsName
    applicationInsightsResourceGroup: resourceGroup().name
    deployerId: deployer().objectId
  }
}

module registry 'modules/registry.bicep' = {
  params: {
    name: 'acr${suffix}'
    location: location
    tags: tags
    projectPrincipalId: project.outputs.principalId
  }
}

module keyVault 'modules/key-vault.bicep' = if (createKeyVault) {
  params: { name: 'kv-${suffix}', location: location, tags: tags, deployerId: deployer().objectId }
}

output projectEndpoint string = project.outputs.endpoint
output projectId string = project.outputs.id
output registryName string = registry.outputs.name
output registryServer string = registry.outputs.server
output keyVaultUri string = createKeyVault ? keyVault!.outputs.uri : ''
output keyVaultId string = createKeyVault ? keyVault!.outputs.id : ''
