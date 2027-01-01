using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Factory.Core;

namespace Factory.Cli;

public sealed record ModelChoice(string Deployment, bool Create, string Name = "", string Version = "", string Sku = "", int Capacity = 0);

public sealed record Member(string Id, string Descriptor);

/// <summary>
/// The answers of the person. They are stored in factory.local.json, which Git ignores, because the
/// ids of a tenant and a subscription do not belong into a public repository. No secret is stored.
/// </summary>
public sealed record FactoryConfig
{
    public const string FileName = "factory.local.json";

    public required string TenantId { get; init; }
    public required string SubscriptionId { get; init; }
    public required string ResourceGroup { get; init; }
    public required bool CreateResourceGroup { get; init; }
    public required string Location { get; init; }
    public required string FoundryName { get; init; }
    public required string FoundryResourceGroup { get; init; }
    public required string FoundryLocation { get; init; }
    public required bool CreateFoundry { get; init; }
    public required string ProjectName { get; init; }
    public required ModelChoice Model { get; init; }
    /// <summary>Another model deployment for single agents, by name of the agent.</summary>
    public Dictionary<string, string> ModelOverrides { get; init; } = [];
    public required string DevOpsOrganization { get; init; }
    public required string DevOpsProject { get; init; }
    public required string DevOpsRepository { get; init; }
    public required string ProductName { get; init; }
    /// <summary>agent-identity, or service-principal as the fallback.</summary>
    public string SignIn { get; init; } = "agent-identity";

    // Filled in by the commands.
    public string? ProjectEndpoint { get; init; }
    public string? ProjectId { get; init; }
    public string? RegistryName { get; init; }
    public string? RegistryServer { get; init; }
    public string? KeyVaultUri { get; init; }
    public string? KeyVaultId { get; init; }
    public string? ServicePrincipalClientId { get; init; }
    public string? ServicePrincipalObjectId { get; init; }
    /// <summary>Object ids of the agent identities in Microsoft Entra ID.</summary>
    public Dictionary<string, string> AgentPrincipals { get; init; } = [];
    /// <summary>The same agents as members of the Azure DevOps organisation, by object id.</summary>
    public Dictionary<string, Member> Members { get; init; } = [];

    [JsonIgnore]
    public DevOpsTarget DevOps => new(DevOpsOrganization, DevOpsProject, DevOpsRepository);

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static FactoryConfig? Load(string root)
    {
        var file = Path.Combine(root, FileName);
        return File.Exists(file) ? JsonSerializer.Deserialize<FactoryConfig>(File.ReadAllText(file), Options) : null;
    }

    public void Save(string root) =>
        File.WriteAllText(Path.Combine(root, FileName), JsonSerializer.Serialize(this, Options) + "\n");

    /// <summary>Values that end up in the parameters file of Bicep.</summary>
    public object Parameters(bool createKeyVault) => new Dictionary<string, object>
    {
        ["$schema"] = "https://schema.management.azure.com/schemas/2019-04-01/deploymentParameters.json#",
        ["contentVersion"] = "1.0.0.0",
        ["parameters"] = new Dictionary<string, object>
        {
            ["location"] = new { value = Location },
            ["foundryName"] = new { value = FoundryName },
            ["foundryResourceGroup"] = new { value = FoundryResourceGroup },
            ["foundryLocation"] = new { value = FoundryLocation },
            ["createFoundry"] = new { value = CreateFoundry },
            ["projectName"] = new { value = ProjectName },
            ["modelDeploymentName"] = new { value = Model.Deployment },
            ["createModelDeployment"] = new { value = Model.Create },
            ["model"] = new { value = new { name = Model.Name, version = Model.Version, sku = Model.Sku, capacity = Model.Capacity } },
            ["createKeyVault"] = new { value = createKeyVault },
        },
    };
}

/// <summary>What Azure and Azure DevOps accept as a name. Checked before a value reaches a command.</summary>
public static partial class Valid
{
    [GeneratedRegex(@"\A[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}\z")] public static partial Regex Id();
    [GeneratedRegex(@"\A[A-Za-z0-9_][A-Za-z0-9_.-]{0,88}[A-Za-z0-9_-]\z")] public static partial Regex ResourceGroup();
    [GeneratedRegex(@"\A[a-z0-9]{3,40}\z")] public static partial Regex Region();
    [GeneratedRegex(@"\A[a-zA-Z0-9][a-zA-Z0-9-]{0,62}[a-zA-Z0-9]\z")] public static partial Regex Foundry();
    [GeneratedRegex(@"\A[a-zA-Z0-9][a-zA-Z0-9_.-]{1,63}\z")] public static partial Regex Deployment();
    [GeneratedRegex(@"\A[A-Za-z0-9]([A-Za-z0-9-]{0,48}[A-Za-z0-9])?\z")] public static partial Regex Organization();
    [GeneratedRegex(@"\A[\p{L}\p{N}_]([\p{L}\p{N} _.-]{0,62}[\p{L}\p{N}_-])?\z")] public static partial Regex DevOpsName();
    [GeneratedRegex(@"\A[1-9][0-9]{0,4}\z")] public static partial Regex Capacity();
    [GeneratedRegex(@"\A/subscriptions/(?<sub>[0-9a-fA-F-]{36})/resourceGroups/(?<group>[^/]+)/providers/Microsoft\.CognitiveServices/accounts/(?<name>[^/]+)\z", RegexOptions.IgnoreCase)]
    public static partial Regex FoundryId();
}
