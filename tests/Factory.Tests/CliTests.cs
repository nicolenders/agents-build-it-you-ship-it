using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.AI.Projects.Agents;
using Factory.Cli;
using Factory.Core;

namespace Factory.Tests;

public sealed class CliTests
{
    private const string Subscription = "00000000-0000-0000-0000-000000000001";
    private const string Tenant = "00000000-0000-0000-0000-000000000002";

    /// <summary>Answers of the Azure CLI by the start of the command. Everything else is an error.</summary>
    private sealed class FakeAz(Dictionary<string, string> answers) : IAzure
    {
        public List<string> Calls { get; } = [];
        public Task<string> RunAsync(params string[] arguments)
        {
            var call = string.Join(' ', arguments);
            Calls.Add(call);
            return answers.OrderByDescending(a => a.Key.Length).FirstOrDefault(a => call.StartsWith(a.Key, StringComparison.Ordinal)).Value is { } answer
                ? Task.FromResult(answer) : throw new FactoryException($"ResourceNotFound: {call}");
        }
        public Task ShowAsync(params string[] arguments) => RunAsync(arguments);
    }

    private static Dictionary<string, string> Account => new()
    {
        ["account list"] = $$"""[{"name":"Old","id":"x","tenantId":"y","state":"Disabled"},{"name":"Demo","id":"{{Subscription}}","tenantId":"{{Tenant}}","state":"Enabled"}]""",
        ["account set"] = "",
        ["resource list"] = "[]",
    };

    private static async Task<(FactoryConfig Config, string Output)> Ask(Dictionary<string, string> az, params string[] lines)
    {
        var output = new StringWriter();
        var config = await new Questions(new(new StringReader(string.Join('\n', lines) + "\n"), output), new FakeAz(az)).AskAsync();
        return (config, output.ToString());
    }

    public static FactoryConfig Config(string signIn = "agent-identity") => new()
    {
        TenantId = Tenant, SubscriptionId = Subscription, ResourceGroup = "rg", CreateResourceGroup = true, Location = "swedencentral",
        FoundryName = "foundry", FoundryResourceGroup = "rg", FoundryLocation = "swedencentral", CreateFoundry = true, ProjectName = "factory",
        Model = new("gpt", true, "gpt", "1", "GlobalStandard", 200), ModelOverrides = new() { ["software-architect"] = "big" },
        DevOpsOrganization = "org", DevOpsProject = "Rooms", DevOpsRepository = "rooms", ProductName = "Room Finder",
        SignIn = signIn, RegistryServer = "acr.azurecr.io",
        KeyVaultUri = signIn == "service-principal" ? "https://kv.vault.azure.net/" : null,
        ServicePrincipalClientId = signIn == "service-principal" ? "client" : null,
    };

    [Fact]
    public async Task Everything_can_be_new()
    {
        var (config, _) = await Ask(Account,
            "1", "n", "", "", "n", "my-foundry", "", "", "", "", "", "", "contoso", "Rooms", "Room Finder", "");
        Assert.Equal((Tenant, Subscription), (config.TenantId, config.SubscriptionId));
        Assert.True(config is { CreateResourceGroup: true, CreateFoundry: true, ResourceGroup: "rg-software-factory", Location: "swedencentral", ProjectName: "software-factory" });
        Assert.Equal(new("gpt-5.4-mini", true, "gpt-5.4-mini", "2026-03-17", "GlobalStandard", 200), config.Model);
        Assert.Equal("room-finder", config.DevOpsRepository);
    }

    [Fact]
    public async Task Everything_can_exist_except_the_project()
    {
        var id = $"/subscriptions/{Subscription}/resourceGroups/rg-ai/providers/Microsoft.CognitiveServices/accounts/company-ai";
        var az = Account;
        az["group show --name rg-apps"] = """{"location":"westeurope"}""";
        az["resource list"] = """[{"name":"company-ai","resourceGroup":"rg-ai"}]""";
        az["resource list --resource-group rg-ai"] = """[{"name":"company-ai/taken"}]""";
        az["cognitiveservices account show"] = """{"kind":"AIServices","location":"swedencentral","properties":{"allowProjectManagement":true}}""";
        az["cognitiveservices account deployment list"] = """[{"name":"gpt-prod","properties":{"model":{"name":"gpt-5.4"}}}]""";
        var (config, output) = await Ask(az, "1", "y", "rg-apps", "y", id, "taken", "rooms", "1", "contoso", "Rooms", "", "");
        Assert.True(config is { CreateResourceGroup: false, Location: "westeurope", CreateFoundry: false, FoundryResourceGroup: "rg-ai", FoundryLocation: "swedencentral" });
        Assert.Contains("taken exists already", output);
        Assert.Equal("rooms", config.ProjectName);
        Assert.Equal(new("gpt-prod", false), config.Model);
    }

    [Theory]
    [InlineData("a b")]
    [InlineData("x & del")]
    [InlineData("%PATH%")]
    [InlineData("a\"b")]
    public void Names_cannot_contain_commands(string name) =>
        Assert.All([Valid.ResourceGroup(), Valid.Foundry(), Valid.Deployment(), Valid.Organization(), Valid.Region()], r => Assert.DoesNotMatch(r, name));

    [Fact]
    public async Task A_project_of_somebody_else_is_never_changed()
    {
        var az = new FakeAz(new() { ["resource list"] = """[{"name":"foundry/factory"}]""" });
        var deployment = new Deployment(Repo.Root, new(TextReader.Null, TextWriter.Null), az, null!);
        await Assert.ThrowsAsync<FactoryException>(() => deployment.ResourcesAsync(Config() with { CreateFoundry = false, CreateResourceGroup = false }));
        Assert.DoesNotContain(az.Calls, c => c.StartsWith("deployment", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_outputs_of_the_deployment_are_kept()
    {
        var az = new FakeAz(new()
        {
            ["group create"] = "", ["deployment group create"] = """
                {"properties":{"outputs":{"projectEndpoint":{"value":"https://f/api/projects/p"},"projectId":{"value":"/p"},"registryName":{"value":"acr"},
                "registryServer":{"value":"acr.azurecr.io"},"keyVaultUri":{"value":""},"keyVaultId":{"value":""}}}}
                """,
        });
        var config = await new Deployment(Repo.Root, new(TextReader.Null, TextWriter.Null), az, null!).ResourcesAsync(Config());
        Assert.Equal(("https://f/api/projects/p", "acr", null), (config.ProjectEndpoint, config.RegistryName, config.KeyVaultUri));
    }

    [Fact]
    public void Parameters_fit_the_bicep_file()
    {
        var names = JsonSerializer.SerializeToNode(Config().Parameters(false))!["parameters"]!.AsObject().Select(p => p.Key).Order();
        var declared = System.Text.RegularExpressions.Regex.Matches(Repo.Text("infra/main.bicep"), @"(?m)^param (\w+)").Select(m => m.Groups[1].Value).Order();
        Assert.Equal(declared, names);
    }

    [Theory]
    [InlineData("backend-developer", "acr.azurecr.io/factory-full:7", "2", "4Gi")]
    [InlineData("mockup-designer", null, null, null)]
    [InlineData("line-manager", "acr.azurecr.io/factory-slim:7", "1", "2Gi")]
    public void Foundry_gets_the_right_image(string name, string? image, string? cpu, string? memory)
    {
        var options = Deployment.Describe(AgentDefinition.Load(Repo.At("agents"), name), Config(), "7");
        var definition = Assert.IsType<HostedAgentDefinition>(options.Definition);
        if (image is not null) Assert.Equal((image, cpu, memory), (definition.ContainerConfiguration.Image, definition.Cpu, definition.Memory));
        Assert.Equal(name, definition.EnvironmentVariables["FACTORY_AGENT"]);
        Assert.DoesNotContain(definition.EnvironmentVariables.Keys, k => k.StartsWith("FOUNDRY_", StringComparison.Ordinal) || k.StartsWith("AGENT_", StringComparison.Ordinal));
    }

    [Fact]
    public void Variables_follow_the_sign_in_and_the_model()
    {
        Assert.Equal("big", Deployment.Variables("software-architect", Config())["FACTORY_MODEL"]);
        Assert.DoesNotContain("FACTORY_KEY_VAULT", Deployment.Variables("backend-developer", Config()).Keys);
        Assert.Equal("client", Deployment.Variables("backend-developer", Config("service-principal"))["FACTORY_CLIENT_ID"]);
    }

    [Fact]
    public void The_routine_only_asks_the_line_manager()
    {
        JsonObject routine = Deployment.Routine(false);
        Assert.False(routine["enabled"]!.GetValue<bool>());
        Assert.Equal("line-manager", routine["action"]!["agent_name"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("Room Finder", "room-finder")]
    [InlineData("Übergrößen 2", "uebergroessen-2")]
    [InlineData("2027", "product")]
    [InlineData("A very long name of a product", "a-very-long-name-of")]
    public void Short_names_fit_azure(string name, string expected) => Assert.Equal(expected, Seed.ShortName(name));

    [Fact]
    public void Answers_survive_a_restart_and_are_ignored_by_git()
    {
        using var folder = new TempFolder();
        (Config() with { Members = new() { ["a"] = new("1", "2") } }).Save(folder.Path);
        Assert.Equal(new Member("1", "2"), FactoryConfig.Load(folder.Path)!.Members["a"]);
        Assert.Contains("*.local.json", Repo.Text(".gitignore"));
    }
}
