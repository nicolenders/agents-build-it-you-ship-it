// The Foundry resource. Only used if there is none yet.
param name string
param location string
param tags object

resource foundry 'Microsoft.CognitiveServices/accounts@2025-06-01' = {
  name: name
  location: location
  tags: tags
  kind: 'AIServices'
  sku: { name: 'S0' }
  identity: { type: 'SystemAssigned' }
  properties: {
    allowProjectManagement: true
    customSubDomainName: name
    // Only Microsoft Entra ID, no API keys.
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
  }
}
