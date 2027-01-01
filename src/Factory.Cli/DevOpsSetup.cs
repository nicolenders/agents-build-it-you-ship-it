using System.Text.Json.Nodes;
using Factory.Core;

namespace Factory.Cli;

/// <summary>
/// Sets up Azure DevOps with the sign-in of the person. Every step looks first whether it has been
/// done, so the command can run again after an error.
/// </summary>
public sealed class DevOpsSetup(AzureDevOps devOps, Terminal terminal, TimeSpan? pause = null)
{
    public const string PipelineFile = "/pipelines/pull-request.yml";
    private const string PipelineName = "Pull request";
    private readonly DevOpsTarget target = devOps.Target;
    private TimeSpan Pause => pause ?? TimeSpan.FromSeconds(3);

    private string Organization(string path) => $"{target.OrganizationUrl}/_apis/{path}";
    private string Project(string path) => $"{target.ProjectUrl}/_apis/{path}";
    private string Entitlements => $"https://vsaex.dev.azure.com/{Uri.EscapeDataString(target.Organization)}/_apis/serviceprincipalentitlements";
    private string Identity(string path) => $"https://vssps.dev.azure.com/{Uri.EscapeDataString(target.Organization)}/_apis/{path}";

    private Task<JsonNode> Get(string url, string version = "7.1") => devOps.SendAsync(HttpMethod.Get, url, version: version);
    private Task<JsonNode> Post(string url, JsonNode body, string version = "7.1") => devOps.SendAsync(HttpMethod.Post, url, body, version);

    public async Task<string> ProjectAsync()
    {
        var projects = (await Get(Organization("projects?$top=1000")))["value"]!.AsArray();
        if (Find(projects, target.Project) is { } existing)
        {
            terminal.Say($"  Project {target.Project} exists.");
            return existing["id"]!.GetValue<string>();
        }
        var processes = (await Get(Organization("process/processes")))["value"]!.AsArray();
        var process = processes.First(p => p!["isDefault"]?.GetValue<bool>() == true)!["id"]!.GetValue<string>();
        await Post(Organization("projects"), new JsonObject
        {
            ["name"] = target.Project,
            ["visibility"] = "private",
            ["capabilities"] = new JsonObject
            {
                ["versioncontrol"] = new JsonObject { ["sourceControlType"] = "Git" },
                ["processTemplate"] = new JsonObject { ["templateTypeId"] = process },
            },
        });
        for (var i = 0; i < 40; i++)
        {
            await Task.Delay(Pause);
            projects = (await Get(Organization("projects?$top=1000")))["value"]!.AsArray();
            if (Find(projects, target.Project) is { } created && created["state"]?.GetValue<string>() == "wellFormed")
            {
                terminal.Say($"  Created the project {target.Project}.");
                return created["id"]!.GetValue<string>();
            }
        }
        throw new FactoryException("Azure DevOps did not finish the project in time. Run the command again.");
    }

    private static JsonNode? Find(JsonArray items, string name) =>
        items.FirstOrDefault(i => i!["name"]!.GetValue<string>().Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Adds an application to the organisation, as a reader of the project. Returns its id and its subject.</summary>
    public async Task<Member> MemberAsync(string name, string objectId, string projectId)
    {
        var result = await Post(Entitlements, new JsonObject
        {
            ["accessLevel"] = new JsonObject { ["accountLicenseType"] = "express" }, // the plan Basic
            ["projectEntitlements"] = new JsonArray(new JsonObject
            {
                ["group"] = new JsonObject { ["groupType"] = "projectReader" },
                ["projectRef"] = new JsonObject { ["id"] = projectId },
            }),
            ["servicePrincipal"] = new JsonObject { ["origin"] = "aad", ["originId"] = objectId, ["subjectKind"] = "servicePrincipal" },
        }, "7.1-preview.1");
        var member = result["servicePrincipalEntitlement"] ?? result["operationResult"]?["result"];
        if (result["isSuccess"]?.GetValue<bool>() == false || member is null)
            throw new FactoryException(
                $"Azure DevOps did not accept the identity of '{name}': {result["operationResult"]?["errors"]?.ToJsonString() ?? "no reason"}. " +
                "See docs/SIGN-IN.md for the fallback.");
        var descriptor = member["servicePrincipal"]!["descriptor"]!.GetValue<string>();
        terminal.Say($"  '{name}' is a member with the plan Basic.");
        return new(member["id"]!.GetValue<string>(), descriptor);
    }

    public async Task<(string Id, bool IsEmpty)> RepositoryAsync(string projectId)
    {
        var all = (await Get(Project("git/repositories")))["value"]!.AsArray();
        if (Find(all, target.Repository) is { } existing)
        {
            terminal.Say($"  Repository {target.Repository} exists.");
            return (existing["id"]!.GetValue<string>(), existing["defaultBranch"] is null);
        }
        var created = await Post(Project("git/repositories"),
            new JsonObject { ["name"] = target.Repository, ["project"] = new JsonObject { ["id"] = projectId } });
        terminal.Say($"  Created the repository {target.Repository}.");
        return (created["id"]!.GetValue<string>(), true);
    }

    /// <summary>
    /// Agents may create branches, push and open pull requests. They are denied everything that would
    /// get a change past the policies. The bits are read by name, because their order is not promised.
    /// </summary>
    public async Task PermissionsAsync(string projectId, string repositoryId, IReadOnlyCollection<string> subjects)
    {
        string[] allow = ["GenericRead", "GenericContribute", "CreateBranch", "PullRequestContribute"];
        string[] deny = ["Administer", "PolicyExempt", "PullRequestBypassPolicy", "EditPolicies", "ManagePermissions",
            "DeleteRepository", "RenameRepository", "CreateRepository", "CreateTag"];
        var spaces = (await Get(Organization("securitynamespaces")))["value"]!.AsArray();
        var git = spaces.First(s => s!["name"]!.GetValue<string>() == "Git Repositories")!;
        int Bits(IEnumerable<string> names) => names.Select(name =>
            git["actions"]!.AsArray().FirstOrDefault(a => a!["name"]!.GetValue<string>() == name)?["bit"]?.GetValue<int>()
            ?? throw new FactoryException($"Azure DevOps no longer has the permission '{name}'. Set the rights by hand, see docs/SETUP.md."))
            .Aggregate(0, (sum, bit) => sum | bit);

        var entries = new JsonArray();
        foreach (var subject in subjects)
        {
            var identity = (await Get(Identity($"identities?subjectDescriptors={Uri.EscapeDataString(subject)}")))["value"]!.AsArray()
                .FirstOrDefault(i => i is not null) ?? throw new FactoryException("Azure DevOps does not know a new member yet. Run the command again in a minute.");
            entries.Add(new JsonObject
            {
                ["descriptor"] = identity["descriptor"]!.GetValue<string>(), ["allow"] = Bits(allow), ["deny"] = Bits(deny),
            });
        }
        await Post(Organization($"accesscontrolentries/{git["namespaceId"]}"), new JsonObject
        {
            ["token"] = $"repoV2/{projectId}/{repositoryId}", ["merge"] = false, ["accessControlEntries"] = entries,
        });
        terminal.Say("  Agents may push branches and open pull requests, and nothing more.");
    }

    public async Task<int> PipelineAsync(string repositoryId)
    {
        var all = (await Get(Project("pipelines?$top=1000")))["value"]!.AsArray();
        var name = $"{PipelineName} {target.Repository}";
        if (Find(all, name) is { } existing) return existing["id"]!.GetValue<int>();
        var created = await Post(Project("pipelines"), new JsonObject
        {
            ["name"] = name,
            ["folder"] = "\\",
            ["configuration"] = new JsonObject
            {
                ["type"] = "yaml",
                ["path"] = PipelineFile,
                ["repository"] = new JsonObject { ["id"] = repositoryId, ["type"] = "azureReposGit" },
            },
        });
        terminal.Say("  Created the pipeline for the checks.");
        return created["id"]!.GetValue<int>();
    }

    /// <summary>
    /// Tells the pipeline which Azure DevOps id belongs to which agent, so that the gate "ownership" can
    /// see who opened a pull request. The value is a variable of the pipeline, because a file in the
    /// repository could be changed by the pull request that is being checked.
    /// </summary>
    public async Task IdentitiesAsync(int pipelineId, IReadOnlyDictionary<string, string> identities)
    {
        var url = Project($"build/definitions/{pipelineId}");
        var definition = await Get(url);
        var variables = definition["variables"] as JsonObject ?? [];
        variables["FACTORY_IDENTITIES"] = new JsonObject
        {
            ["value"] = string.Join(';', identities.OrderBy(i => i.Key, StringComparer.Ordinal).Select(i => $"{i.Key}={i.Value}")),
            ["allowOverride"] = false,
        };
        definition["variables"] = variables.Parent is null ? variables : variables.DeepClone();
        await devOps.SendAsync(HttpMethod.Put, url, definition.DeepClone());
        terminal.Say("  The pipeline knows the identities of the agents.");
    }

    /// <summary>The person who runs the command. This person has to approve every pull request.</summary>
    public async Task<(string Id, string Name)> MeAsync()
    {
        var user = (await Get(Organization("connectionData"), "7.1-preview.1"))["authenticatedUser"]!;
        return (user["id"]!.GetValue<string>(), user["providerDisplayName"]!.GetValue<string>());
    }

    public async Task PoliciesAsync(string repositoryId, int pipelineId, string approverId)
    {
        var types = (await Get(Project("policy/types")))["value"]!.AsArray();
        var existing = (await Get(Project("policy/configurations?$top=1000")))["value"]!.AsArray();
        foreach (var (type, settings) in Policies(repositoryId, pipelineId, approverId))
        {
            var typeId = types.FirstOrDefault(t => t!["displayName"]!.GetValue<string>() == type)?["id"]!.GetValue<string>()
                ?? throw new FactoryException($"Azure DevOps has no policy '{type}'. Set it by hand, see docs/SETUP.md.");
            var body = new JsonObject
            {
                ["isEnabled"] = true, ["isBlocking"] = true, ["type"] = new JsonObject { ["id"] = typeId }, ["settings"] = settings,
            };
            var old = existing.FirstOrDefault(p => p!["type"]!["id"]!.GetValue<string>() == typeId
                && p["settings"]?["scope"]?.AsArray().Any(s => s!["repositoryId"]?.GetValue<string>() == repositoryId) == true);
            if (old is null) await Post(Project("policy/configurations"), body);
            else await devOps.SendAsync(HttpMethod.Put, Project($"policy/configurations/{old["id"]}"), body);
            terminal.Say($"  Policy on main: {type}");
        }
    }

    public static IEnumerable<(string Type, JsonObject Settings)> Policies(string repositoryId, int pipelineId, string approverId)
    {
        JsonArray Scope() => [new JsonObject { ["repositoryId"] = repositoryId, ["refName"] = "refs/heads/main", ["matchKind"] = "Exact" }];
        // creatorVoteCounts lets the one person of this project approve their own pull requests. An agent
        // gains nothing from it, because the second policy asks for exactly this person.
        yield return ("Minimum number of reviewers", new()
        {
            ["scope"] = Scope(), ["minimumApproverCount"] = 1, ["creatorVoteCounts"] = true, ["allowDownvotes"] = false, ["resetOnSourcePush"] = true,
        });
        yield return ("Required reviewers", new()
        {
            ["scope"] = Scope(), ["requiredReviewerIds"] = new JsonArray(approverId), ["minimumApproverCount"] = 1, ["creatorVoteCounts"] = true,
            ["message"] = "A person decides whether the line moves on.",
        });
        yield return ("Build", new()
        {
            ["scope"] = Scope(), ["buildDefinitionId"] = pipelineId, ["displayName"] = "Gates and tests",
            // Runs again when main has changed, so that two green pull requests cannot break main together.
            ["queueOnSourceUpdateOnly"] = false, ["manualQueueOnly"] = false, ["validDuration"] = 0,
        });
        yield return ("Comment requirements", new() { ["scope"] = Scope() });
    }

    public async Task RemoveMemberAsync(string id) =>
        await devOps.SendAsync(HttpMethod.Delete, $"{Entitlements}/{Uri.EscapeDataString(id)}", version: "7.1-preview.1");
}
