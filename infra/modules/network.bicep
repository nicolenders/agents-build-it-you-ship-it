// A private network, so that the database has no address on the internet.
param location string
param applicationName string
param suffix string
param tags object

resource network 'Microsoft.Network/virtualNetworks@2026-05-01' = {
  name: 'vnet-${applicationName}-${suffix}'
  location: location
  tags: tags
  properties: {
    addressSpace: { addressPrefixes: ['10.20.0.0/24'] }
  }

  resource app 'subnets' = {
    name: 'app'
    properties: {
      addressPrefix: '10.20.0.0/27'
      delegations: [
        { name: 'container-apps', properties: { serviceName: 'Microsoft.App/environments' } }
      ]
    }
  }

  resource database 'subnets' = {
    name: 'database'
    // Two subnets of one network cannot be changed at the same time.
    dependsOn: [app]
    properties: {
      addressPrefix: '10.20.0.32/28'
      delegations: [
        { name: 'postgresql', properties: { serviceName: 'Microsoft.DBforPostgreSQL/flexibleServers' } }
      ]
    }
  }
}

resource dnsZone 'Microsoft.Network/privateDnsZones@2024-06-01' = {
  name: '${applicationName}-${suffix}.private.postgres.database.azure.com'
  location: 'global'
  tags: tags

  resource link 'virtualNetworkLinks' = {
    name: 'app'
    location: 'global'
    properties: {
      registrationEnabled: false
      virtualNetwork: { id: network.id }
    }
  }
}

output appSubnetId string = network::app.id
output databaseSubnetId string = network::database.id
output databaseDnsZoneId string = dnsZone.id
