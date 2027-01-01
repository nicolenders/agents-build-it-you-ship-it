using Azure.Core;
using Azure.Identity;
using Factory.Core;

namespace Factory.Host;

/// <summary>The settings that the deployment gives to every agent. None of them is a secret.</summary>
public sealed record Settings(
    string Agent, string Model, DevOpsTarget DevOps, string Files, string Work, string Python, Uri? Project)
{
    public static Settings Read(Func<string, string?> get)
    {
        string Need(string name) => get(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"The setting {name} is missing. Deploy the agent again.");
        var home = get("HOME") is { Length: > 0 } h ? h : "/tmp";
        return new(
            Need("FACTORY_AGENT"), Need("FACTORY_MODEL"),
            new(Need("FACTORY_DEVOPS_ORGANIZATION"), Need("FACTORY_DEVOPS_PROJECT"), Need("FACTORY_DEVOPS_REPOSITORY")),
            get("FACTORY_FILES") ?? "/app/factory", Path.Combine(home, "factory-work"), get("FACTORY_PYTHON") ?? "python3",
            get("FOUNDRY_PROJECT_ENDPOINT") is { Length: > 0 } endpoint ? new Uri(endpoint) : null);
    }

    /// <summary>
    /// How an agent signs in to Azure DevOps. The default is its own agent identity. The fallback is one
    /// service principal for all agents, whose secret is read from Key Vault with the agent identity.
    /// See docs/SIGN-IN.md.
    /// </summary>
    public static TokenCredential DevOpsCredential(Func<string, string?> get, TokenCredential own) =>
        get("FACTORY_DEVOPS_SIGN_IN") switch
        {
            null or "" or "agent-identity" => own,
            "service-principal" => new KeyVaultPrincipal(
                own, new(get("FACTORY_KEY_VAULT") ?? ""), get("FACTORY_TENANT_ID") ?? "", get("FACTORY_CLIENT_ID") ?? ""),
            var other => throw new InvalidOperationException($"FACTORY_DEVOPS_SIGN_IN has the unknown value '{other}'."),
        };

    /// <summary>Foundry offers the agent identity where other services offer a managed identity.</summary>
    public static TokenCredential OwnIdentity(bool hosted) => hosted
        ? new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned)
        : new AzureCliCredential();
}

/// <summary>Reads the secret of the service principal when it is needed and keeps it only in memory.</summary>
public sealed class KeyVaultPrincipal(TokenCredential own, Uri vault, string tenant, string client) : TokenCredential
{
    public const string SecretName = "azure-devops";
    private static readonly HttpClient Http = new();
    private readonly SemaphoreSlim gate = new(1, 1);
    private ClientSecretCredential? principal;

    public override AccessToken GetToken(TokenRequestContext context, CancellationToken stop) =>
        GetTokenAsync(context, stop).AsTask().GetAwaiter().GetResult();

    public override async ValueTask<AccessToken> GetTokenAsync(TokenRequestContext context, CancellationToken stop)
    {
        await gate.WaitAsync(stop);
        try { principal ??= await CreateAsync(stop); }
        finally { gate.Release(); }
        return await principal.GetTokenAsync(context, stop);
    }

    private async Task<ClientSecretCredential> CreateAsync(CancellationToken stop)
    {
        var token = await own.GetTokenAsync(new(["https://vault.azure.net/.default"]), stop);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(vault, $"/secrets/{SecretName}?api-version=7.4"));
        request.Headers.Authorization = new("Bearer", token.Token);
        using var response = await Http.SendAsync(request, stop);
        if (!response.IsSuccessStatusCode)
            throw new FactoryException($"Key Vault answered {(int)response.StatusCode}. See docs/SIGN-IN.md in the factory branch.");
        var secret = (await response.Content.ReadFromJsonAsync<Secret>(stop))!.Value;
        return new(tenant, client, secret);
    }

    private sealed record Secret(string Value);
}
