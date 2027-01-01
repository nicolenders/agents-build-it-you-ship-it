using System.ComponentModel;
using System.Text;
using Factory.Core;
using Microsoft.Extensions.AI;

namespace Factory.Host;

/// <summary>
/// The tools of the line manager. The order is decided here and not by the model: start_next
/// refuses as long as anything waits for a person.
/// </summary>
public sealed class LineTools(
    LineFacts facts, AzureDevOps devOps, IAgentStarter starter, IReadOnlyList<string> line, IReadOnlySet<string> agents, int maxOpen)
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public IList<AITool> Create() =>
    [
        Tool(LineStatus, "line_status"), Tool(StartWish, "start_wish"), Tool(StartNext, "start_next"),
        Tool(ContinueStation, "continue_station"), Tool(StartStation, "start_station"),
        Tool(StartReport, "start_report"), Tool(RunStatus, "run_status"),
    ];

    private static AIFunction Tool(Delegate method, string name) => AIFunctionFactory.Create(method, name);

    [Description("Shows where every requirement stands, or only one.")]
    public Task<string> LineStatus([Description("Such as REQ-007. Empty for all.")] string? requirement = null, CancellationToken stop = default) =>
        Guard(async () =>
        {
            var all = await ReadAsync(requirement, stop);
            return all.Count == 0 ? "There are no requirements yet. Start with a wish." : string.Join("\n\n", all.Select(Show));
        });

    [Description("Starts the requirements engineer with a new wish, in the words of the person.")]
    public Task<string> StartWish(string wish, CancellationToken stop = default) => Guard(async () =>
    {
        if (string.IsNullOrWhiteSpace(wish)) throw new FactoryException("Ask the person for the wish.");
        var id = await facts.NextRequirementAsync(stop);
        return await StartAsync(Line.First, id, $"Turn this wish into the new requirement {id}. Nobody can answer in this chat.\n\nThe wish:\n{wish}", stop);
    });

    [Description("Starts the next station of a requirement. Refuses if something waits for a person.")]
    public Task<string> StartNext(string requirement, CancellationToken stop = default) => Guard(async () =>
    {
        var status = await OneAsync(requirement, stop);
        if (status.Decision is { } decision) throw new FactoryException(decision);
        if (status.IsFinished) throw new FactoryException($"{requirement} has passed all stations. A person can publish it with the release pipeline.");
        if (status.Next is not { } next) throw new FactoryException($"The line waits.\n{Show(status)}");
        var open = (await ReadAsync(null, stop)).SelectMany(s => s.Stations).Count(s => s.Branch is not null);
        if (open >= maxOpen)
            throw new FactoryException($"{open} agents have open work, and the limit is {maxOpen}. Merge or close something first.");
        return await StartAsync(next, requirement, Task(next, requirement), stop);
    });

    [Description("Starts the agent again that has open work, so that it reads comments and failed checks or finishes a stopped run.")]
    public Task<string> ContinueStation(string requirement, CancellationToken stop = default) => Guard(async () =>
    {
        var status = await OneAsync(requirement, stop);
        var station = status.Stations.FirstOrDefault(s => s.Branch is not null)
            ?? throw new FactoryException($"No agent has open work on {requirement}. Use start_next.");
        var run = await starter.StartAsync(station.Agent,
            $"Continue your work on {requirement}. Call start_task with {requirement}, then read_feedback. " +
            "Answer open comments with changes, and repair failed checks that your change caused. " +
            "If everything is fine, say so and change nothing. Nobody can answer in this chat.", stop);
        return Started(station.Agent, requirement, run);
    });

    [Description("Starts one station out of order. Only if a person has asked for exactly this in the chat.")]
    public Task<string> StartStation(string requirement, string agent, [Description("What to do and why, in the words of the person.")] string reason, CancellationToken stop = default) =>
        Guard(async () =>
        {
            if (!agents.Contains(agent)) throw new FactoryException($"Agents: {string.Join(", ", agents.Order())}.");
            var status = await OneAsync(requirement, stop);
            if (status.Title is null) throw new FactoryException($"{requirement} is not on main yet. Merge it first.");
            if (status.Stations.FirstOrDefault(s => s.Branch is not null) is { } busy)
                throw new FactoryException($"'{busy.Agent}' has open work on {requirement}. Merge, close or continue it first.");
            return await StartAsync(agent, requirement, $"{Task(agent, requirement)}\n\nThe person says: {reason}", stop);
        });

    [Description("Starts the project lead, who writes a status report.")]
    public Task<string> StartReport([Description("Date as YYYY-MM-DD.")] string date, string audience, CancellationToken stop = default) =>
        Guard(async () =>
        {
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out _)) throw new FactoryException("Write the date as YYYY-MM-DD.");
            var run = await starter.StartAsync("project-lead",
                $"Write the status report for {date}. Audience: {audience}. Call start_task without a requirement. Nobody can answer in this chat.", stop);
            return Started("project-lead", "the report", run);
        });

    [Description("Asks Foundry whether a run that you started is still active.")]
    public Task<string> RunStatus(string agent, string run, CancellationToken stop = default) => Guard(async () =>
        agents.Contains(agent) ? await starter.StatusAsync(agent, run, stop) : throw new FactoryException("This agent does not exist."));

    private static string Task(string agent, string requirement) =>
        $"Do your job for {requirement}. Call start_task with {requirement} first. Work through your steps and end with finish_task. " +
        "If your part needs no change, add only the work record and explain why. " +
        "Nobody can answer in this chat, so use needsAnswer if you cannot go on without a decision.";

    /// <summary>The branch is created first. If two calls come at the same time, only one of them gets it.</summary>
    private async Task<string> StartAsync(string agent, string requirement, string task, CancellationToken stop)
    {
        var branch = await facts.NextBranchAsync(agent, requirement, stop);
        if (!await devOps.CreateBranchAsync(branch.Name, stop))
            throw new FactoryException($"'{agent}' has already started with {requirement}.");
        try
        {
            return Started(agent, requirement, await starter.StartAsync(agent, task, stop));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Without this, the line would wait for an agent that never started.
            await devOps.DeleteBranchAsync(branch.Name, await devOps.MainCommitAsync(stop), stop);
            throw new FactoryException($"'{agent}' did not start: {e.Message}", e);
        }
    }

    private static string Started(string agent, string requirement, string run) =>
        $"Started '{agent}' for {requirement}. Run: {run}. It ends with a pull request.";

    private async Task<IReadOnlyList<LineStatus>> ReadAsync(string? requirement, CancellationToken stop)
    {
        if (!string.IsNullOrWhiteSpace(requirement) && !Names.IsRequirement(requirement))
            throw new FactoryException("Write the requirement as REQ-007.");
        return [.. (await facts.ReadAsync(string.IsNullOrWhiteSpace(requirement) ? null : requirement, stop)).Select(f => Line.Compute(line, f))];
    }

    private async Task<LineStatus> OneAsync(string requirement, CancellationToken stop) =>
        (await ReadAsync(Names.IsRequirement(requirement) ? requirement : throw new FactoryException("Write the requirement as REQ-007."), stop))
            .SingleOrDefault() ?? throw new FactoryException($"{requirement} does not exist.");

    private string Show(LineStatus status)
    {
        var text = new StringBuilder($"{status.Requirement} {(status.Title is null ? "(not merged yet)" : $"<data kind=\"title\">{status.Title}</data>")}\n");
        foreach (var s in status.Stations)
            text.AppendLine($"- {s.Agent}: " + s.State switch
            {
                StationState.Ready => "ready to start",
                StationState.Working => "works, or has stopped without a pull request",
                StationState.NeedsAnswer => "needs an answer from a person in the comments of " + devOps.Target.PullRequestUrl(s.PullRequest!.Value),
                StationState.NeedsReview => "waits for the review of a person: " + devOps.Target.PullRequestUrl(s.PullRequest!.Value),
                StationState.Done => "merged",
                _ => "later",
            });
        if (status.Decision is { } decision) text.AppendLine($"Decision needed: {decision}");
        return text.ToString().TrimEnd();
    }

    private async Task<string> Guard(Func<Task<string>> action)
    {
        await gate.WaitAsync();
        try { return await action(); }
        catch (FactoryException e) { return $"ERROR: {e.Message}"; }
        catch (Exception e) when (e is HttpRequestException or FormatException or InvalidOperationException)
        {
            return $"ERROR: {e.GetType().Name}: {e.Message}";
        }
        finally { gate.Release(); }
    }
}
