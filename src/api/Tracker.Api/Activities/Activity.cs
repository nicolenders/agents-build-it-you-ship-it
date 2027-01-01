namespace Tracker.Api.Activities;

public enum Workstream
{
    Training,
    Tools,
    Processes,
    Governance,
}

public enum ActivityState
{
    Planned,
    Active,
    Done,
    Stopped,
}

public sealed class Activity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required Workstream Stream { get; set; }
    public required ActivityState State { get; set; }
    public required DateOnly StartsOn { get; set; }
    public required DateOnly EndsOn { get; set; }
    public required int Progress { get; set; }
    public required Guid AccountableId { get; set; }
    public List<Guid> ContributorIds { get; set; } = [];
    public List<string> Links { get; set; } = [];
    public List<Milestone> Milestones { get; } = [];
    public List<ActivityResult> Results { get; } = [];

    /// <summary>Changes with every update, so that nobody overwrites the work of somebody else.</summary>
    public uint Version { get; set; }
}

public sealed class Milestone
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ActivityId { get; init; }
    public required string Title { get; set; }
    public required DateOnly DueOn { get; set; }
    public DateOnly? ReachedOn { get; set; }
}

public sealed class ActivityResult
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ActivityId { get; init; }
    public required string Text { get; set; }
    public required DateOnly Date { get; set; }
}
