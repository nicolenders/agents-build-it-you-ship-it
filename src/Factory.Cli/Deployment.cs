using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.Core;
using Factory.Core;

namespace Factory.Cli;

/// <summary>Creates the resources in Azure and the agents in the Foundry project.</summary>
public sealed class Deployment(string root, Terminal terminal, IAzure az, TokenCredential credential)
{
    private const string AgentConsumer = "eed3b665-ab3a-47b6-8f48-c9382fb1dad6"; // Foundry Agent Consumer
    private const string SecretsUser = "4633458b-17de-408a-b874-0445c86b69e6"; // Key Vault Secrets User
    private const string Api = "v1";

    public static IReadOnlyList<AgentDefinition> Agents(string root) => AgentDefinition.LoadAll(Path.Combine(root, "agents"));

    public async Task PreviewAsync(FactoryConfig config)
    {
        if (await az.TryJsonAsync("group", "show", "--name", config.ResourceGroup, "--subscription", config.SubscriptionId) is null)
        {
            terminal.Say($"The resource group {config.ResourceGroup} does not exist yet. Azure can only compare with one that exists.");
            terminal.Say("The command 'deploy' creates it. Everything that it then contains is described in infra/main.bicep.");
            return;
        }
        await WithParametersAsync(config, file => az.ShowAsync(["deployment", "group", "what-if", .. Target(config, file)]));
    }

    public async Task<FactoryConfig> ResourcesAsync(FactoryConfig config)
    {
        if (config.ProjectId is null && !config.CreateFoundry
            && await Questions.ProjectExistsAsync(az, config.FoundryResourceGroup, config.FoundryName, config.ProjectName))
            throw new FactoryException(
                $"The Foundry project {config.ProjectName} exists already, and this factory has not created it. Run 'init' and choose another name.");
        if (config.CreateResourceGroup)
            await az.RunAsync("group", "create", "--name", config.ResourceGroup, "--location", config.Location, "--subscription", config.SubscriptionId);

        terminal.Say("Creating the resources. This takes some minutes.");
        JsonNode? result = null;
        await WithParametersAsync(config, async file => result = await az.JsonAsync(["deployment", "group", "create", .. Target(config, file)]));
        string Output(string name) => result?["properties"]?["outputs"]?[name]?["value"]?.GetValue<string>()
            ?? throw new FactoryException($"The deployment has no output '{name}'.");
        return config with
        {
            ProjectEndpoint = Output("projectEndpoint"), ProjectId = Output("projectId"),
            RegistryName = Output("registryName"), RegistryServer = Output("registryServer"),
            KeyVaultUri = Output("keyVaultUri") is { Length: > 0 } uri ? uri : null,
            KeyVaultId = Output("keyVaultId") is { Length: > 0 } id ? id : null,
        };
    }

    private string[] Target(FactoryConfig config, string parameters) =>
    [
        "--subscription", config.SubscriptionId, "--resource-group", config.ResourceGroup, "--name", "software-factory",
        "--template-file", Path.Combine(root, "infra", "main.bicep"), "--parameters", "@" + parameters,
    ];

    private static async Task WithParametersAsync(FactoryConfig config, Func<string, Task> action)
    {
        var file = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(file, JsonSerializer.Serialize(config.Parameters(config.SignIn == "service-principal")));
            await action(file);
        }
        finally { File.Delete(file); }
    }

    /// <summary>Two images: agents without a shell do not get compilers and browsers.</summary>
    public async Task<string> ImagesAsync(FactoryConfig config)
    {
        var tag = DateTime.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var target in new[] { "slim", "full" })
        {
            terminal.Say($"Building the image '{target}' in the registry {config.RegistryName}.");
            await az.ShowAsync("acr", "build", "--subscription", config.SubscriptionId, "--registry", config.RegistryName!,
                "--image", $"factory-{target}:{tag}", "--target", target, "--platform", "linux/amd64",
                "--file", Path.Combine(root, "Dockerfile"), root);
        }
        return tag;
    }

    public AIProjectClient Client(FactoryConfig config) =>
        new(new Uri(config.ProjectEndpoint ?? throw new FactoryException("There is no Foundry project yet. Run 'deploy' first.")), credential);

    public async Task<FactoryConfig> AgentsAsync(FactoryConfig config, string tag)
    {
        var client = Client(config).AgentAdministrationClient;
        var versions = new List<(string Name, string Version)>();
        foreach (var agent in Agents(root))
        {
            var version = await AfterRolesAsync(async () => (await client.CreateAgentVersionAsync(agent.Name, Describe(agent, config, tag))).Value);
            versions.Add((agent.Name, version.Version));
            terminal.Say($"  {agent.Name}: version {version.Version} is being created.");
        }

        var principals = new Dictionary<string, string>();
        foreach (var (name, number) in versions)
        {
            var deadline = DateTime.UtcNow.AddMinutes(15);
            while (true)
            {
                var version = (await client.GetAgentVersionAsync(name, number)).Value;
                if (version.Status == AgentVersionStatus.Active)
                {
                    principals[name] = version.InstanceIdentity?.PrincipalId
                        ?? throw new FactoryException($"Foundry gave '{name}' no identity of its own.");
                    terminal.Say($"  {name}: ready.");
                    break;
                }
                if (version.Status == AgentVersionStatus.Failed)
                    throw new FactoryException($"'{name}' did not start. Look at its logs in Foundry, tab Logs.");
                if (DateTime.UtcNow > deadline) throw new FactoryException($"'{name}' was not ready after 15 minutes. Run 'deploy' again.");
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }

        // Only the line manager may start other agents.
        await GrantAsync(principals[Names.LineManager], AgentConsumer, config.ProjectId!);
        if (config.KeyVaultId is { } vault)
            foreach (var principal in principals.Values) await GrantAsync(principal, SecretsUser, vault);
        return config with { AgentPrincipals = principals };
    }

    /// <summary>A role that was assigned a moment ago can need some minutes until it works.</summary>
    private static async Task<T> AfterRolesAsync<T>(Func<Task<T>> action)
    {
        for (var i = 1; ; i++)
        {
            try { return await action(); }
            catch (System.ClientModel.ClientResultException e) when (e.Status is 401 or 403 && i < 10) { await Task.Delay(TimeSpan.FromSeconds(30)); }
        }
    }

    public static ProjectsAgentVersionCreationOptions Describe(AgentDefinition agent, FactoryConfig config, string tag)
    {
        var full = agent.Has("execute");
        var definition = new HostedAgentDefinition(
            [new ProtocolVersionRecord(ProjectsAgentProtocol.Responses, "2.0.0")], full ? "2" : "1", full ? "4Gi" : "2Gi")
        {
            ContainerConfiguration = new($"{config.RegistryServer}/factory-{(full ? "full" : "slim")}:{tag}"),
            SessionConfiguration = new() { IdleTimeout = TimeSpan.FromMinutes(5) },
        };
        foreach (var (name, value) in Variables(agent.Name, config)) definition.EnvironmentVariables[name] = value;
        return new(definition) { Description = agent.Description };
    }

    public static IReadOnlyDictionary<string, string> Variables(string agent, FactoryConfig config)
    {
        var values = new Dictionary<string, string>
        {
            ["FACTORY_AGENT"] = agent,
            ["FACTORY_MODEL"] = config.ModelOverrides.GetValueOrDefault(agent, config.Model.Deployment),
            ["FACTORY_DEVOPS_ORGANIZATION"] = config.DevOpsOrganization,
            ["FACTORY_DEVOPS_PROJECT"] = config.DevOpsProject,
            ["FACTORY_DEVOPS_REPOSITORY"] = config.DevOpsRepository,
            ["FACTORY_DEVOPS_SIGN_IN"] = config.SignIn,
        };
        if (config.SignIn == "service-principal")
        {
            values["FACTORY_KEY_VAULT"] = config.KeyVaultUri ?? throw new FactoryException("The Key Vault is missing. Run 'sign-in shared' again.");
            values["FACTORY_TENANT_ID"] = config.TenantId;
            values["FACTORY_CLIENT_ID"] = config.ServicePrincipalClientId ?? throw new FactoryException("The service principal is missing. Run 'sign-in shared' again.");
        }
        return values;
    }

    private async Task GrantAsync(string principal, string role, string scope)
    {
        for (var i = 1; ; i++)
        {
            try
            {
                await az.RunAsync("role", "assignment", "create", "--assignee-object-id", principal,
                    "--assignee-principal-type", "ServicePrincipal", "--role", role, "--scope", scope);
                return;
            }
            // A new identity needs a moment until all of Microsoft Entra ID knows it.
            catch (FactoryException e) when (i < 6 && e.Message.Contains("PrincipalNotFound", StringComparison.Ordinal))
            {
                await Task.Delay(TimeSpan.FromSeconds(10));
            }
        }
    }

    /// <summary>A Foundry routine that asks the line manager every 15 minutes to go on. It never merges.</summary>
    public async Task AutomaticAsync(FactoryConfig config, bool on, HttpClient http)
    {
        var endpoint = config.ProjectEndpoint ?? throw new FactoryException("There is no Foundry project yet. Run 'deploy' first.");
        using var request = new HttpRequestMessage(HttpMethod.Put, $"{endpoint.TrimEnd('/')}/routines/check-the-line?api-version={Api}")
        {
            Content = JsonContent.Create(Routine(on)),
        };
        request.Headers.Authorization = new("Bearer", (await credential.GetTokenAsync(new(["https://ai.azure.com/.default"]), default)).Token);
        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new FactoryException($"Foundry answered {(int)response.StatusCode}: {AzureDevOps.Shorten(await response.Content.ReadAsStringAsync(), 500)}");
    }

    public static JsonObject Routine(bool on) => new()
    {
        ["description"] = "Starts the next station of every requirement whose last pull request is merged.",
        ["enabled"] = on,
        ["triggers"] = new JsonObject
        {
            ["every-15-minutes"] = new JsonObject { ["type"] = "schedule", ["cron_expression"] = "*/15 * * * *", ["time_zone"] = "UTC" },
        },
        ["action"] = new JsonObject
        {
            ["type"] = "invoke_agent_responses_api", ["agent_name"] = Names.LineManager, ["input"] = "Check the line.",
        },
    };

    public async Task DeleteAgentsAsync(FactoryConfig config)
    {
        var client = Client(config).AgentAdministrationClient;
        foreach (var name in config.AgentPrincipals.Keys)
        {
            await client.DeleteAgentAsync(name);
            terminal.Say($"  Deleted the agent {name}.");
        }
    }

    /// <summary>The fallback: one service principal for all agents. The secret goes from Entra to Key Vault and nowhere else.</summary>
    public async Task<FactoryConfig> ServicePrincipalAsync(FactoryConfig config)
    {
        if (config.ServicePrincipalClientId is null)
        {
            var app = await az.JsonAsync("ad", "app", "create", "--display-name", $"software-factory-{config.ProjectName}", "--sign-in-audience", "AzureADMyOrg");
            var id = app!["appId"]!.GetValue<string>();
            var principal = await az.JsonAsync("ad", "sp", "create", "--id", id);
            config = config with { ServicePrincipalClientId = id, ServicePrincipalObjectId = principal!["id"]!.GetValue<string>() };
        }
        return config;
    }

    public async Task SecretAsync(FactoryConfig config)
    {
        var secret = (await az.JsonAsync("ad", "app", "credential", "reset", "--id", config.ServicePrincipalClientId!, "--display-name", "factory", "--years", "1"))!
            ["password"]!.GetValue<string>();
        var file = Path.GetTempFileName(); // readable only for this user
        try
        {
            await File.WriteAllTextAsync(file, secret);
            await az.RunAsync("keyvault", "secret", "set", "--vault-name", new Uri(config.KeyVaultUri!).Host.Split('.')[0], "--name", "azure-devops",
                "--file", file, "--encoding", "utf-8", "--expires", DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture),
                "--output", "none");
        }
        finally { File.Delete(file); }
        terminal.Say("  The secret is in Key Vault. It expires in one year; run 'sign-in shared' again before that.");
    }
}
