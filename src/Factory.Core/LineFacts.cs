using System.Text.RegularExpressions;

namespace Factory.Core;

/// <summary>Reads the state of the line from Azure DevOps.</summary>
public sealed partial class LineFacts(AzureDevOps devOps)
{
    public async Task<IReadOnlyList<RequirementFacts>> ReadAsync(string? only = null, CancellationToken stop = default)
    {
        var files = await devOps.FilesOnMainAsync("spec/requirements", stop);
        var requests = await devOps.PullRequestsAsync(stop);
        var closed = requests.GroupBy(p => p.Branch).Where(g => g.All(p => p.Status != "active")).Select(g => g.Key).ToHashSet();
        var branches = (await devOps.BranchesAsync(stop)).Where(b => !closed.Contains(b)).ToList();
        var open = requests.Where(p => p.Status == "active")
            .Select(p => new OpenPullRequest(p.Id, p.Branch, p.IsDraft)).ToList();

        var folders = files.Select(f => Folder().Match(f)).Where(m => m.Success)
            .GroupBy(m => m.Groups["id"].Value).ToDictionary(g => g.Key, g => g.First().Value);
        var ids = folders.Keys
            .Union(branches.Concat(open.Select(p => p.Branch)).Select(b => AgentBranch.Parse(b)?.Scope).Where(Names.IsRequirement)!)
            .Where(id => only is null || id == only).Order(StringComparer.Ordinal);

        var result = new List<RequirementFacts>();
        foreach (var id in ids)
        {
            var (title, stations, records) = ((string?)null, (IReadOnlyList<string>?)null, new List<MergedRecord>());
            if (folders.TryGetValue(id!, out var folder) && files.Contains($"{folder}/requirement.md"))
            {
                var meta = Yaml.Frontmatter<Requirement>(await devOps.TextOnMainAsync($"{folder}/requirement.md", stop)).Meta;
                title = meta.Title;
                stations = meta.Stations;
                foreach (var file in files.Where(f => f.StartsWith($"{folder}/records/", StringComparison.Ordinal)))
                    if (Record().Match(file) is { Success: true } name)
                    {
                        var record = Yaml.Read<WorkRecord>(await devOps.TextOnMainAsync(file, stop));
                        records.Add(new(int.Parse(name.Groups["number"].Value), name.Groups["agent"].Value,
                            record.NextStep?.Agent, [.. record.Impact.Where(i => i.Urgency == "now").Select(i => i.Agent)]));
                    }
            }
            result.Add(new(id!, title, stations, records, open, branches));
        }
        return result;
    }

    /// <summary>The number that the next new requirement gets. Open branches count, so that no number is used twice.</summary>
    public async Task<string> NextRequirementAsync(CancellationToken stop = default)
    {
        var files = await devOps.FilesOnMainAsync("spec/requirements", stop);
        var branches = await devOps.BranchesAsync(stop);
        var used = files.Select(f => Folder().Match(f)).Where(m => m.Success).Select(m => m.Groups["id"].Value)
            .Concat(branches.Select(b => AgentBranch.Parse(b)?.Scope).Where(Names.IsRequirement)!)
            .Select(id => int.Parse(id![4..])).DefaultIfEmpty(0).Max();
        return $"REQ-{used + 1:000}";
    }

    /// <summary>The branch for the next piece of work of an agent. The number is the one of its work record.</summary>
    public async Task<AgentBranch> NextBranchAsync(string agent, string? requirement, CancellationToken stop = default)
    {
        var files = requirement is null
            ? await devOps.FilesOnMainAsync("factory/records", stop)
            : [.. (await devOps.FilesOnMainAsync("spec/requirements", stop))
                .Where(f => f.StartsWith($"spec/requirements/{requirement}-", StringComparison.Ordinal))];
        var number = files.Select(f => Record().Match(f)).Where(m => m.Success)
            .Select(m => int.Parse(m.Groups["number"].Value)).DefaultIfEmpty(0).Max() + 1;
        var scope = requirement ?? "task";
        var abandoned = (await devOps.PullRequestsAsync(stop)).Where(p => p.Status == "abandoned")
            .Select(p => AgentBranch.Parse(p.Branch))
            .Where(b => b is not null && b.Agent == agent && b.Scope == scope && b.Number == number)
            .Select(b => b!.Try).DefaultIfEmpty(0).Max();
        return new(agent, scope, number, abandoned + 1);
    }

    [GeneratedRegex(@"\Aspec/requirements/(?<id>REQ-[0-9]{3})-[^/]+")]
    private static partial Regex Folder();

    [GeneratedRegex(@"/records/(?<number>[0-9]{3})-(?<agent>[a-z-]+)\.yml\z")]
    private static partial Regex Record();

    private sealed class Requirement
    {
        public string Title { get; set; } = "";
        public List<string>? Stations { get; set; }
    }

    private sealed class WorkRecord
    {
        public Step? NextStep { get; set; }
        public List<Affected> Impact { get; set; } = [];
    }

    private sealed class Step { public string? Agent { get; set; } }

    private sealed class Affected
    {
        public string Agent { get; set; } = "";
        public string Urgency { get; set; } = "";
    }
}
