using System.Text.Json.Nodes;
using Factory.Core;

namespace Factory.Cli;

/// <summary>Asks what exists already, and looks it up in Azure. Nothing is created here.</summary>
public sealed class Questions(Terminal terminal, IAzure az)
{
    private static string Text(JsonNode? node, string name) => node?[name]?.ToString() ?? "";

    public async Task<FactoryConfig> AskAsync()
    {
        terminal.Say("1. Azure");
        var (tenant, subscription) = await AccountAsync();

        terminal.Say("\n2. Resource group");
        var (group, createGroup, location) = await ResourceGroupAsync();

        terminal.Say("\n3. Microsoft Foundry resource");
        var foundry = await FoundryAsync(subscription, group, location);

        terminal.Say("\n4. Foundry project. The factory always gets a new one.");
        var project = await ProjectAsync(foundry);

        terminal.Say("\n5. Model");
        var model = await ModelAsync(foundry);

        terminal.Say("\n6. Azure DevOps. The organisation has to use the same tenant.");
        var organization = terminal.Ask("Name of the organisation, as in https://dev.azure.com/NAME", null, Valid.Organization());
        var devOpsProject = terminal.Ask("Project for your product. It is created if it does not exist", null, Valid.DevOpsName());
        var product = terminal.Ask("Name of the product, as people should read it", devOpsProject, Valid.DevOpsName());
        var repository = terminal.Ask("Name of the new repository", Seed.ShortName(product), Valid.DevOpsName());

        return new()
        {
            TenantId = tenant, SubscriptionId = subscription,
            ResourceGroup = group, CreateResourceGroup = createGroup, Location = location,
            FoundryName = foundry.Name, FoundryResourceGroup = foundry.Group, FoundryLocation = foundry.Location, CreateFoundry = foundry.Create,
            ProjectName = project, Model = model,
            DevOpsOrganization = organization, DevOpsProject = devOpsProject, DevOpsRepository = repository, ProductName = product,
        };
    }

    private async Task<(string Tenant, string Subscription)> AccountAsync()
    {
        var accounts = (await az.JsonAsync("account", "list"))?.AsArray().Where(a => Text(a, "state") == "Enabled").ToList() ?? [];
        if (accounts.Count == 0) throw new FactoryException("You are not signed in. Run: az login --tenant YOUR-TENANT");
        var index = terminal.Choose("Subscription",
            [.. accounts.Select(a => $"{Text(a, "name")} ({Text(a, "id")}), tenant {Text(a, "tenantId")}")]);
        var chosen = accounts[index];
        await az.RunAsync("account", "set", "--subscription", Text(chosen, "id"));
        return (Text(chosen, "tenantId"), Text(chosen, "id"));
    }

    private async Task<(string Name, bool Create, string Location)> ResourceGroupAsync()
    {
        while (true)
        {
            var exists = terminal.Confirm("Is there a resource group you want to use?", false);
            var name = terminal.Ask("Name of the resource group", exists ? null : "rg-software-factory", Valid.ResourceGroup());
            var found = await az.TryJsonAsync("group", "show", "--name", name);
            if (exists && found is null) { terminal.Say($"{name} does not exist in this subscription."); continue; }
            if (found is not null)
            {
                if (!exists && !terminal.Confirm($"{name} exists already. Use it?", true)) continue;
                return (name, false, Text(found, "location"));
            }
            return (name, true, terminal.Ask("Region", "swedencentral", Valid.Region(), "Write the region without spaces, such as swedencentral."));
        }
    }

    private sealed record Foundry(string Name, string Group, string Location, bool Create);

    private async Task<Foundry> FoundryAsync(string subscription, string group, string location)
    {
        while (true)
        {
            if (!terminal.Confirm("Is there a Foundry resource you want to use?", false))
            {
                var name = terminal.Ask("Name of the new resource. It has to be unique in all of Azure", null, Valid.Foundry()).ToLowerInvariant();
                if (await FindAsync(name) is null) return new(name, group, location, true);
                terminal.Say($"{name} exists already in this subscription.");
                continue;
            }
            var answer = terminal.Ask("Name or resource id of the Foundry resource");
            if (Valid.FoundryId().Match(answer) is { Success: true } id)
            {
                if (!id.Groups["sub"].Value.Equals(subscription, StringComparison.OrdinalIgnoreCase))
                {
                    terminal.Say("This resource is in another subscription. Choose that subscription in step 1.");
                    continue;
                }
                answer = id.Groups["name"].Value;
            }
            if (!Valid.Foundry().IsMatch(answer) || await FindAsync(answer) is not { } found)
            {
                terminal.Say("There is no such Foundry resource in this subscription.");
                continue;
            }
            var resourceGroup = Text(found, "resourceGroup");
            var account = await az.JsonAsync("cognitiveservices", "account", "show", "--name", answer, "--resource-group", resourceGroup);
            if (Text(account, "kind") != "AIServices" || account?["properties"]?["allowProjectManagement"]?.GetValue<bool>() != true)
            {
                terminal.Say($"{answer} cannot hold Foundry projects (kind {Text(account, "kind")}). Upgrade it in the Azure portal, or create a new one.");
                continue;
            }
            return new(answer, resourceGroup, Text(account, "location"), false);
        }
    }

    private async Task<JsonNode?> FindAsync(string name) =>
        (await az.JsonAsync("resource", "list", "--resource-type", "Microsoft.CognitiveServices/accounts"))?.AsArray()
            .FirstOrDefault(r => Text(r, "name").Equals(name, StringComparison.OrdinalIgnoreCase));

    private async Task<string> ProjectAsync(Foundry foundry)
    {
        while (true)
        {
            var name = terminal.Ask("Name of the new project", "software-factory", Valid.Foundry());
            if (foundry.Create || !await ProjectExistsAsync(az, foundry.Group, foundry.Name, name)) return name;
            terminal.Say($"The project {name} exists already. Choose another name, so that nothing in it is changed.");
        }
    }

    public static async Task<bool> ProjectExistsAsync(IAzure az, string group, string foundry, string project) =>
        (await az.JsonAsync("resource", "list", "--resource-group", group, "--resource-type", "Microsoft.CognitiveServices/accounts/projects"))
            ?.AsArray().Any(r => Text(r, "name").Equals($"{foundry}/{project}", StringComparison.OrdinalIgnoreCase)) == true;

    private async Task<ModelChoice> ModelAsync(Foundry foundry)
    {
        if (!foundry.Create)
        {
            var existing = (await az.JsonAsync("cognitiveservices", "account", "deployment", "list",
                "--name", foundry.Name, "--resource-group", foundry.Group))?.AsArray().Select(d => d!).ToList() ?? [];
            if (existing.Count > 0)
            {
                var options = existing.Select(d => $"{Text(d, "name")} ({Text(d["properties"]?["model"], "name")})").Append("Create a new deployment").ToList();
                var index = terminal.Choose("Model deployment", options);
                if (index < existing.Count) return new(Text(existing[index], "name"), false);
            }
        }
        terminal.Say("The model needs tool calling. Its type decides where data is processed: GlobalStandard anywhere, DataZoneStandard within the EU or the USA.");
        var name = terminal.Ask("Model", "gpt-5.4-mini", Valid.Deployment());
        var version = terminal.Ask("Version", name == "gpt-5.4-mini" ? "2026-03-17" : null, Valid.Deployment());
        var sku = terminal.Ask("Type", "GlobalStandard", Valid.Deployment());
        var capacity = terminal.Ask("Quota in 1,000 tokens per minute", "200", Valid.Capacity());
        return new(terminal.Ask("Name of the deployment", name, Valid.Deployment()), true, name, version, sku, int.Parse(capacity));
    }
}
