param location string
param applicationName string
param suffix string
param tags object

resource logs 'Microsoft.OperationalInsights/workspaces@2026-03-01' = {
  name: 'log-${applicationName}-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${applicationName}-${suffix}'
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}

output logAnalyticsName string = logs.name
output applicationInsightsName string = insights.name
