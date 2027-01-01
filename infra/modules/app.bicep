param location string
param applicationName string
param suffix string
param tags object
param image string
param publicAccess bool
param subnetId string
param logAnalyticsName string
param applicationInsightsName string
param identityId string
param identityClientId string

@description('Contains no password: the application signs in with its managed identity.')
param databaseConnection string

resource logs 'Microsoft.OperationalInsights/workspaces@2026-03-01' existing = {
  name: logAnalyticsName
}

resource insights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: applicationInsightsName
}

resource environment 'Microsoft.App/managedEnvironments@2026-07-01' = {
  name: 'cae-${applicationName}-${suffix}'
  location: location
  tags: tags
  properties: {
    vnetConfiguration: { infrastructureSubnetId: subnetId }
    workloadProfiles: [{ name: 'Consumption', workloadProfileType: 'Consumption' }]
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
    // Azure sets OTEL_EXPORTER_OTLP_ENDPOINT in the container, and the application then sends its traces there.
    appInsightsConfiguration: { connectionString: insights.properties.ConnectionString }
    openTelemetryConfiguration: { tracesConfiguration: { destinations: ['appInsights'] } }
  }
}

resource app 'Microsoft.App/containerApps@2026-07-01' = {
  name: 'ca-${applicationName}'
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identityId}': {} }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      // A new version takes over only after it is ready. Older ones stay in the list.
      activeRevisionsMode: 'Single'
      maxInactiveRevisions: 5
      ingress: { external: publicAccess, targetPort: 8080, transport: 'http', allowInsecure: false }
    }
    template: {
      containers: [
        {
          name: 'app'
          image: image
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
            // HTTPS ends before the container. Without this, the cookie would not be marked as secure.
            { name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED', value: 'true' }
            { name: 'ConnectionStrings__Database', value: databaseConnection }
            { name: 'Database__ManagedIdentityClientId', value: identityClientId }
            { name: 'Database__MigrateOnStart', value: 'true' }
          ]
          probes: [
            { type: 'Startup', httpGet: { path: '/health/live', port: 8080 }, periodSeconds: 3, failureThreshold: 40 }
            { type: 'Liveness', httpGet: { path: '/health/live', port: 8080 }, periodSeconds: 10 }
            { type: 'Readiness', httpGet: { path: '/health/ready', port: 8080 }, periodSeconds: 10 }
          ]
        }
      ]
      scale: { minReplicas: 1, maxReplicas: 2 }
    }
  }
}

output address string = 'https://${app.properties.configuration.ingress.fqdn}'
