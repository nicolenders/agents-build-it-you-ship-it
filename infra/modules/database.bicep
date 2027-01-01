param location string
param applicationName string
param suffix string
param tags object
param subnetId string
param privateDnsZoneId string

@description('Name and object ID of the managed identity of the application.')
param administratorName string
param administratorObjectId string
param backupRetentionDays int
param sku { name: string, tier: string }

resource server 'Microsoft.DBforPostgreSQL/flexibleServers@2026-10-01' = {
  name: 'psql-${applicationName}-${suffix}'
  location: location
  tags: tags
  sku: sku
  properties: {
    version: '18'
    storage: { storageSizeGB: 32 }
    backup: { backupRetentionDays: backupRetentionDays, geoRedundantBackup: 'Disabled' }
    highAvailability: { mode: 'Disabled' }
    network: { delegatedSubnetResourceId: subnetId, privateDnsZoneArmResourceId: privateDnsZoneId }
    authConfig: { activeDirectoryAuth: 'Enabled', passwordAuth: 'Disabled', tenantId: tenant().tenantId }
  }

  resource administrator 'administrators' = {
    name: administratorObjectId
    properties: {
      principalName: administratorName
      principalType: 'ServicePrincipal'
      tenantId: tenant().tenantId
    }
  }

  resource data 'databases' = {
    name: 'app'
    // The server accepts one change at a time.
    dependsOn: [administrator]
  }
}

output serverName string = server.name
output host string = server.properties.fullyQualifiedDomainName
output databaseName string = server::data.name
