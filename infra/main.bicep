// The product on Azure Container Apps with Azure Database for PostgreSQL. A starting point:
// nobody has deployed it yet, see README.md.
targetScope = 'resourceGroup'

@description('Short name of the product. It becomes part of all resource names: lowercase letters, numbers and hyphens.')
@minLength(2)
@maxLength(20)
param applicationName string

@description('Short name of the environment. It becomes part of all resource names.')
@maxLength(8)
param environmentName string

param location string = resourceGroup().location

@description('The image to run, with its digest: ghcr.io/owner/name@sha256:...')
param image string

@description('Opens the application to the internet. Keep this off until the sign-in for production is built.')
param publicAccess bool = false

@description('How long a backup of the database is kept, in days.')
@minValue(7)
@maxValue(35)
param backupRetentionDays int = 14

@description('Size of the database server.')
param databaseSku { name: string, tier: 'Burstable' | 'GeneralPurpose' | 'MemoryOptimized' } = {
  name: 'Standard_B1ms'
  tier: 'Burstable'
}

var suffix = '${environmentName}-${uniqueString(resourceGroup().id)}'
var tags = {
  application: applicationName
  environment: environmentName
}

// The application uses this identity to sign in to the database. There is no password.
resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' = {
  name: 'id-${applicationName}-${suffix}'
  location: location
  tags: tags
}

module network 'modules/network.bicep' = {
  params: { location: location, applicationName: applicationName, suffix: suffix, tags: tags }
}

module monitoring 'modules/monitoring.bicep' = {
  params: { location: location, applicationName: applicationName, suffix: suffix, tags: tags }
}

module database 'modules/database.bicep' = {
  params: {
    location: location
    applicationName: applicationName
    suffix: suffix
    tags: tags
    subnetId: network.outputs.databaseSubnetId
    privateDnsZoneId: network.outputs.databaseDnsZoneId
    administratorName: identity.name
    administratorObjectId: identity.properties.principalId
    backupRetentionDays: backupRetentionDays
    sku: databaseSku
  }
}

module app 'modules/app.bicep' = {
  params: {
    location: location
    applicationName: applicationName
    suffix: suffix
    tags: tags
    image: image
    publicAccess: publicAccess
    subnetId: network.outputs.appSubnetId
    logAnalyticsName: monitoring.outputs.logAnalyticsName
    applicationInsightsName: monitoring.outputs.applicationInsightsName
    identityId: identity.id
    identityClientId: identity.properties.clientId
    databaseConnection: 'Host=${database.outputs.host};Database=${database.outputs.databaseName};Username=${identity.name};SSL Mode=VerifyFull'
  }
}

output address string = app.outputs.address
output databaseServer string = database.outputs.serverName
