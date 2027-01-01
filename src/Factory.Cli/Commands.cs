using System.Diagnostics;
using Azure.Identity;
using Factory.Core;

namespace Factory.Cli;

public sealed class Commands(string root, Terminal terminal, IAzure az)
{
    private const string Help = """
        The software factory in Microsoft Foundry

          up                everything in order: init, deploy, connect
          init              asks for the connection to Azure and Azure DevOps, creates nothing
          preview           shows what 'deploy' would change in Azure
          deploy            creates the resources, builds the images and publishes the agents
          connect           sets up the Azure DevOps project for the product
          test [agent]      asks one agent or all of them whether they reach Azure DevOps
          auto on|off       lets the line manager look for merged work every 15 minutes
          sign-in shared    fallback: one service principal signs in to Azure DevOps for all agents
          sign-in own       back to one identity per agent
          remove            deletes the agents and their access, keeps the product

        Sign in first: az login --tenant YOUR-TENANT
        """;

    // Without redirects, a missing sign-in is an error and not a page.
    private readonly HttpClient http = new(new SocketsHttpHandler { AllowAutoRedirect = false });

    public static string FindRoot(string folder)
    {
        for (var f = new DirectoryInfo(folder); f is not null; f = f.Parent)
            if (File.Exists(Path.Combine(f.FullName, "Factory.slnx"))) return f.FullName;
        throw new FactoryException("Run this command inside the repository of the factory.");
    }

    private FactoryConfig Config => FactoryConfig.Load(root) ?? throw new FactoryException("Nothing is set up yet. Run 'init' first.");

    private static AzureCliCredential Credential(FactoryConfig config) => new(new AzureCliCredentialOptions { TenantId = config.TenantId });
    private Deployment Deployment(FactoryConfig config) => new(root, terminal, az, Credential(config));

    public async Task RunAsync(string[] args)
    {
        switch (args)
        {
            case ["up"]:
                if (FactoryConfig.Load(root) is null || terminal.Confirm("There are answers from before. Ask again?", false)) await InitAsync();
                if (await DeployAsync()) await ConnectAsync();
                break;
            case ["init"]: await InitAsync(); break;
            case ["preview"]: await Deployment(Config).PreviewAsync(Config); break;
            case ["deploy"]: await DeployAsync(); break;
            case ["connect"]: await ConnectAsync(); break;
            case ["test"]: await TestAsync(null); break;
            case ["test", var agent]: await TestAsync(agent); break;
            case ["auto", "on" or "off"]: await AutomaticAsync(args[1] == "on"); break;
            case ["sign-in", "shared"]: await SharedAsync(); break;
            case ["sign-in", "own"]: await OwnAsync(); break;
            case ["remove"]: await RemoveAsync(); break;
            default: terminal.Say(Help); break;
        }
    }

    private async Task InitAsync()
    {
        if (FactoryConfig.Load(root) is { ProjectId: not null } old
            && !terminal.Confirm($"The project {old.ProjectName} is set up already. New answers replace the connection to it. Go on?", false)) return;
        var config = await new Questions(terminal, az).AskAsync();
        config.Save(root);
        terminal.Say($"\nSaved in {FactoryConfig.FileName}. Git ignores this file. Nothing has been created yet.");
    }

    private async Task<bool> DeployAsync()
    {
        var config = Config;
        string Mark(bool create) => create ? "new" : "exists, is used";
        terminal.Say($"""

            This is what the factory uses in Azure:
              Subscription     {config.SubscriptionId}
              Resource group   {config.ResourceGroup} ({Mark(config.CreateResourceGroup)}), {config.Location}
              Foundry          {config.FoundryName} ({Mark(config.CreateFoundry)})
              Project          {config.ProjectName} ({(config.ProjectId is null ? "new" : "from this factory")})
              Model            {config.Model.Deployment} ({Mark(config.Model.Create)})
              Also new         container registry, Log Analytics, Application Insights{(config.SignIn == "service-principal" ? ", Key Vault" : "")}
              Agents           {Factory.Cli.Deployment.Agents(root).Count}

            This costs money, see docs/OPERATION.md.
            """);
        if (!terminal.Confirm("Create or update it?", false)) return false;
        await DeployAsync(config);
        terminal.Say("\nThe agents are published. Next: 'connect', if Azure DevOps is not set up yet.");
        return true;
    }

    private async Task DeployAsync(FactoryConfig config)
    {
        var deployment = Deployment(config);
        config = await deployment.ResourcesAsync(config);
        config.Save(root);
        var tag = await deployment.ImagesAsync(config);
        (await deployment.AgentsAsync(config, tag)).Save(root);
    }

    private async Task ConnectAsync()
    {
        var config = Config;
        if (config.AgentPrincipals.Count == 0) throw new FactoryException("There are no agents yet. Run 'deploy' first.");
        var shared = config.SignIn == "service-principal";
        var identities = shared
            ? new Dictionary<string, string> { ["unknown-agent"] = config.ServicePrincipalObjectId! }
            : config.AgentPrincipals;
        var devOps = new AzureDevOps(http, Credential(config), config.DevOps);
        var setup = new DevOpsSetup(devOps, terminal);
        var (personId, person) = await setup.MeAsync();
        terminal.Say($"""

            This is what the factory sets up in Azure DevOps:
              Organisation     {config.DevOpsOrganization}
              Project          {config.DevOpsProject}, created if it does not exist
              Repository       {config.DevOpsRepository}, filled with the starting point if it is empty
              Members          {identities.Count} with the plan Basic. Five users per organisation are free, every further one costs money.
              Rights           agents push branches and open pull requests, but cannot merge
              Policies         on main: approval by {person}, green checks, no open comments
            """);
        if (!terminal.Confirm("Set it up?", false)) return;

        var projectId = await setup.ProjectAsync();
        var members = new Dictionary<string, string>();
        foreach (var (name, objectId) in identities)
        {
            if (!config.Members.TryGetValue(objectId, out var member))
            {
                member = await setup.MemberAsync(name, objectId, projectId);
                config.Members[objectId] = member;
                config.Save(root);
            }
            members[name] = member.Id;
        }
        var (repositoryId, isEmpty) = await setup.RepositoryAsync(projectId);
        if (isEmpty) await SeedAsync(config, devOps);
        else terminal.Say("  The repository has content already. Nothing in it is changed.");
        await setup.PermissionsAsync(projectId, repositoryId, [.. identities.Values.Select(id => config.Members[id].Descriptor)]);
        var pipeline = await setup.PipelineAsync(repositoryId, "Pull request", "/pipelines/pull-request.yml");
        await setup.PipelineAsync(repositoryId, "Release", "/pipelines/release.yml");
        await setup.IdentitiesAsync(pipeline, members);
        await setup.PoliciesAsync(repositoryId, pipeline, personId);
        terminal.Say($"""

            Done. Open your project at https://ai.azure.com, choose the agent '{Names.LineManager}', and write your first wish.
            Repository: {config.DevOps.GitUrl}
            Check the connection with 'test {Names.LineManager}'.
            """);
    }

    private async Task SeedAsync(FactoryConfig config, AzureDevOps devOps)
    {
        var folder = Directory.CreateTempSubdirectory("factory-seed-").FullName;
        try
        {
            await Seed.CreateAsync(root, folder, config,
                GitSetting("user.name") ?? "Software Factory", GitSetting("user.email") ?? "factory@localhost");
            await Seed.GitWithTokenAsync(folder, await devOps.TokenAsync(), "push", "--quiet", config.DevOps.GitUrl, "main:main");
            terminal.Say("  Pushed the starting point of the product to main.");
        }
        finally { Seed.Delete(folder); }
    }

    private string? GitSetting(string name)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, ArgumentList = { "config", name } };
        using var process = Process.Start(start)!;
        var value = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return value.Length > 0 ? value : null;
    }

    private async Task TestAsync(string? only)
    {
        var config = Config;
        var names = Factory.Cli.Deployment.Agents(root).Select(a => a.Name).Where(n => only is null || n == only).ToList();
        if (names.Count == 0) throw new FactoryException($"There is no agent '{only}'.");
        if (only is null && !terminal.Confirm($"This starts {names.Count} agents and uses some tokens. Go on?", true)) return;
        var agents = new FoundryAgents(Deployment(config).Client(config));
        foreach (var name in names)
        {
            var question = name == Names.LineManager
                ? "This is a test of the connection. Call line_status once and repeat its answer word for word. Start nothing."
                : "This is a test of the connection. Call check_connection once, repeat its answer word for word and stop. Start no task.";
            terminal.Say($"\n## {name}\n{await agents.AskAsync(name, question)}");
        }
        terminal.Say("\nRead the answers. An agent reaches Azure DevOps if there is no ERROR.");
    }

    private async Task AutomaticAsync(bool on)
    {
        await Deployment(Config).AutomaticAsync(Config, on, http);
        terminal.Say(on
            ? "The line manager now looks every 15 minutes for merged work and starts the next station. Every look uses some tokens. You still merge."
            : "The line manager only works when you write to it.");
    }

    private async Task SharedAsync()
    {
        terminal.Say("""
            This is the fallback for an organisation that does not accept the identities of the agents. It creates
            an application in Microsoft Entra ID, a Key Vault and a secret that expires after one year. All agents
            then look the same in Azure DevOps, and a check can no longer compare the agent with its files.
            """);
        if (!terminal.Confirm("Create it and publish all agents again?", false)) return;
        var deployment = Deployment(Config);
        var config = await deployment.ServicePrincipalAsync(Config) with { SignIn = "service-principal" };
        config.Save(root);
        config = await deployment.ResourcesAsync(config);
        config.Save(root);
        await deployment.SecretAsync(config);
        (await deployment.AgentsAsync(config, await deployment.ImagesAsync(config))).Save(root);
        terminal.Say("\nNext: 'connect', so that Azure DevOps knows the service principal.");
    }

    private async Task OwnAsync()
    {
        if (!terminal.Confirm("Publish all agents again, each with its own identity?", false)) return;
        await DeployAsync(Config with { SignIn = "agent-identity" });
        terminal.Say("\nNext: 'connect'. The service principal and the Key Vault stay until you delete them.");
    }

    private async Task RemoveAsync()
    {
        var config = Config;
        terminal.Say($"""
            This deletes the agents in the Foundry project {config.ProjectName} with their conversations, and takes
            their access to Azure DevOps away. The product, its repository and its pipeline stay.
            """);
        if (terminal.Ask("Write the name of the Foundry project to go on") != config.ProjectName) throw new FactoryException("The name is different. Nothing was deleted.");
        await Deployment(config).DeleteAgentsAsync(config);
        config = config with { AgentPrincipals = [] };
        config.Save(root);
        var setup = new DevOpsSetup(new(http, Credential(config), config.DevOps), terminal);
        foreach (var (objectId, member) in config.Members.ToList())
        {
            await setup.RemoveMemberAsync(member.Id);
            config.Members.Remove(objectId);
            config.Save(root);
        }
        terminal.Say($"""

            These resources still exist and can cost money. Delete them in the Azure portal if you no longer need them:
              {config.ProjectId}
              the registry {config.RegistryName}, Log Analytics{(config.KeyVaultId is null ? "" : ", the Key Vault")} in {config.ResourceGroup}
            """);
    }
}
