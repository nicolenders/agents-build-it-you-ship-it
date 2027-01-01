namespace Factory.Core;

public enum StationState
{
    /// <summary>All stations before are done. This one can start.</summary>
    Ready,
    /// <summary>A branch exists, but no pull request yet. The agent works, or it has stopped.</summary>
    Working,
    /// <summary>The pull request is a draft, because the agent needs an answer.</summary>
    NeedsAnswer,
    /// <summary>The pull request waits for a person.</summary>
    NeedsReview,
    /// <summary>The record of the agent is on main, so a person has merged it.</summary>
    Done,
    /// <summary>A station before is not done.</summary>
    Waiting,
}

public sealed record Station(string Agent, StationState State, int? PullRequest = null, string? Branch = null);

/// <summary>A work record that is on main.</summary>
public sealed record MergedRecord(int Number, string Agent, string? NextAgent, IReadOnlyList<string> UrgentAgents);

public sealed record OpenPullRequest(int Id, string Branch, bool IsDraft);

/// <summary>Everything the line knows about one requirement. All of it comes from Azure DevOps.</summary>
public sealed record RequirementFacts(
    string Id,
    string? Title,
    IReadOnlyList<string>? Stations,
    IReadOnlyList<MergedRecord> Records,
    IReadOnlyList<OpenPullRequest> PullRequests,
    IReadOnlyList<string> Branches);

public sealed record LineStatus(string Requirement, string? Title, IReadOnlyList<Station> Stations, string? Decision)
{
    /// <summary>The station that may start without asking a person again. Null if something waits.</summary>
    public string? Next => Decision is null ? Stations.FirstOrDefault(s => s.State == StationState.Ready)?.Agent : null;
    public bool IsFinished => Stations.All(s => s.State == StationState.Done);
}

/// <summary>
/// The order of the stations. There is no stored state: what is merged is done. So a lost session
/// changes nothing, and nobody can move the line forward without a merge.
/// </summary>
public static class Line
{
    public const string First = "requirements-engineer";

    public static IReadOnlyList<string> Parse(string yaml) => Yaml.Read<File>(yaml).Stations;

    public static LineStatus Compute(IReadOnlyList<string> line, RequirementFacts facts)
    {
        var order = line.Where(a => a == First || facts.Stations is null || facts.Stations.Contains(a)).ToList();
        var records = facts.Records.OrderBy(r => r.Number).ToList();
        var active = Active(facts);
        var stations = new List<Station>();
        var open = false;

        foreach (var agent in order)
        {
            var mine = active.Where(a => a.Branch.Agent == agent).ToList();
            if (mine.Count > 0)
            {
                stations.AddRange(mine.Select(a => new Station(agent, a.State, a.PullRequest, a.Branch.Name)));
                open = true;
                continue;
            }
            // An agent that names itself as the next step has split its work into several pull requests.
            var last = records.LastOrDefault(r => r.Agent == agent);
            var done = last is not null && last.NextAgent != agent;
            // Requirements that people wrote themselves have no record of the first station.
            done |= agent == First && facts.Title is not null && last is null;
            stations.Add(new(agent, done ? StationState.Done : open ? StationState.Waiting : StationState.Ready));
            open |= !done;
        }

        // Somebody outside the order works, for example after a finding in a review.
        foreach (var other in active.Where(a => !order.Contains(a.Branch.Agent)))
        {
            stations.Insert(0, new(other.Branch.Agent, other.State, other.PullRequest, other.Branch.Name));
            open = true;
        }
        if (active.Count > 0)
            stations = [.. stations.Select(s => s.State == StationState.Ready ? s with { State = StationState.Waiting } : s)];

        return new(facts.Id, facts.Title, stations, active.Count > 0 ? null : NeedsDecision(records, stations));
    }

    /// <summary>A review can send the work back. Which way to go is not a question for a program.</summary>
    private static string? NeedsDecision(List<MergedRecord> records, List<Station> stations)
    {
        if (records.LastOrDefault() is not { } last) return null;
        var back = last.UrgentAgents
            .Where(a => a != last.Agent && stations.Any(s => s.Agent == a && s.State == StationState.Done)).ToList();
        return back.Count == 0
            ? null
            : $"'{last.Agent}' asks {string.Join(" and ", back)} to act now. A person decides: send the work back, or name the station that goes on. Both are start_station.";
    }

    private static List<(AgentBranch Branch, StationState State, int? PullRequest)> Active(RequirementFacts facts)
    {
        var result = new List<(AgentBranch, StationState, int?)>();
        foreach (var name in facts.Branches.Union(facts.PullRequests.Select(p => p.Branch)))
        {
            if (AgentBranch.Parse(name) is not { } branch || branch.Scope != facts.Id) continue;
            var request = facts.PullRequests.FirstOrDefault(p => p.Branch == name);
            if (request is null && facts.Records.Any(r => r.Number == branch.Number)) continue; // merged, but not deleted
            result.Add((branch, request switch
            {
                null => StationState.Working,
                { IsDraft: true } => StationState.NeedsAnswer,
                _ => StationState.NeedsReview,
            }, request?.Id));
        }
        return result;
    }

    private sealed class File { public List<string> Stations { get; set; } = []; }
}
