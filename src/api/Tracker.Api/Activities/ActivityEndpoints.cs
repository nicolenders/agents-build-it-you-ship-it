using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Access;
using Tracker.Api.Data;
using Tracker.Api.People;
using Tracker.Api.Common;

namespace Tracker.Api.Activities;

public sealed record ActivityRequest(
    string? Title,
    string? Description,
    Workstream Stream,
    ActivityState State,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    int? Progress,
    Guid? AccountableId,
    IReadOnlyList<Guid>? ContributorIds,
    IReadOnlyList<string>? Links,
    uint Version);

public sealed record MilestoneRequest(string? Title, DateOnly? DueOn);

public sealed record ResultRequest(string? Text, DateOnly? Date);

public sealed record ActivitySummary(
    Guid Id, string Title, Workstream Stream, ActivityState State, int Progress, PersonResponse Accountable);

public sealed record MilestoneResponse(Guid Id, string Title, DateOnly DueOn, DateOnly? ReachedOn, bool Overdue);

public sealed record ResultResponse(Guid Id, string Text, DateOnly Date);

public sealed record ActivityResponse(
    Guid Id,
    string Title,
    string Description,
    Workstream Stream,
    ActivityState State,
    DateOnly StartsOn,
    DateOnly EndsOn,
    int Progress,
    PersonResponse Accountable,
    IReadOnlyList<PersonResponse> Contributors,
    IReadOnlyList<string> Links,
    IReadOnlyList<MilestoneResponse> Milestones,
    IReadOnlyList<ResultResponse> Results,
    uint Version);

/// <summary>The way other topics ask about activities, see ADR-001.</summary>
public sealed class ActivityDirectory(TrackerDb db)
{
    public Task<string?> TitleAsync(Guid id, CancellationToken cancel) =>
        db.Activities.Where(a => a.Id == id).Select(a => (string?)a.Title).SingleOrDefaultAsync(cancel);
}

public static class ActivityEndpoints
{
    public static void MapActivities(this IEndpointRouteBuilder api)
    {
        var activities = api.MapGroup("/activities");
        activities.MapGet("", ListAsync).WithName("ListActivities");
        activities.MapGet("/{id:guid}", GetAsync).WithName("GetActivity");

        var editing = activities.MapGroup("").RequireAuthorization(AccessRules.CanEdit);
        editing.MapPost("", CreateAsync).WithName("CreateActivity");
        editing.MapPut("/{id:guid}", UpdateAsync).WithName("UpdateActivity");
        editing.MapPost("/{id:guid}/milestones", AddMilestoneAsync).WithName("AddMilestone");
        editing.MapPut("/{id:guid}/milestones/{milestoneId:guid}/reached", ReachMilestoneAsync).WithName("ReachMilestone");
        editing.MapPost("/{id:guid}/results", AddResultAsync).WithName("AddResult");
    }

    private static async Task<List<ActivitySummary>> ListAsync(
        TrackerDb db, PersonDirectory people, Workstream? stream, ActivityState? state, Guid? personId, CancellationToken cancel)
    {
        var names = await people.NamesAsync(cancel);
        var found = await db.Activities.AsNoTracking()
            .Where(a => stream == null || a.Stream == stream)
            .Where(a => state == null || a.State == state)
            .Where(a => personId == null || a.AccountableId == personId)
            .OrderBy(a => a.Title)
            .ToListAsync(cancel);
        return [.. found.Select(a => new ActivitySummary(a.Id, a.Title, a.Stream, a.State, a.Progress, Named(a.AccountableId, names)))];
    }

    private static async Task<Results<Ok<ActivityResponse>, NotFound<ErrorResponse>>> GetAsync(
        Guid id, TrackerDb db, PersonDirectory people, Calendar calendar, CancellationToken cancel)
    {
        var activity = await FindAsync(db, id, cancel);
        return activity is null
            ? Failures.NotFound()
            : TypedResults.Ok(await ResponseAsync(activity, people, calendar, cancel));
    }

    private static async Task<Results<Created<ActivityResponse>, BadRequest<ErrorResponse>>> CreateAsync(
        ActivityRequest request, TrackerDb db, PersonDirectory people, Calendar calendar, CancellationToken cancel)
    {
        var checks = await CheckAsync(request, people, cancel);
        if (checks.Failed)
        {
            return checks.Response();
        }

        var activity = new Activity
        {
            Title = request.Title!.Trim(),
            Description = "",
            Stream = request.Stream,
            State = request.State,
            StartsOn = request.StartsOn!.Value,
            EndsOn = request.EndsOn!.Value,
            Progress = request.Progress!.Value,
            AccountableId = request.AccountableId!.Value,
        };
        Apply(request, activity);
        db.Activities.Add(activity);
        await db.SaveChangesAsync(cancel);
        return TypedResults.Created($"/api/activities/{activity.Id}", await ResponseAsync(activity, people, calendar, cancel));
    }

    private static async Task<Results<Ok<ActivityResponse>, BadRequest<ErrorResponse>, NotFound<ErrorResponse>, Conflict<ErrorResponse>>> UpdateAsync(
        Guid id, ActivityRequest request, TrackerDb db, PersonDirectory people, Calendar calendar, CancellationToken cancel)
    {
        var checks = await CheckAsync(request, people, cancel);
        if (checks.Failed)
        {
            return checks.Response();
        }

        var activity = await FindAsync(db, id, cancel);
        if (activity is null)
        {
            return Failures.NotFound();
        }

        db.Entry(activity).Property(a => a.Version).OriginalValue = request.Version;
        Apply(request, activity);
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failures.Conflict("activity.changedByOthers");
        }

        return TypedResults.Ok(await ResponseAsync(activity, people, calendar, cancel));
    }

    private static async Task<Results<NoContent, BadRequest<ErrorResponse>, NotFound<ErrorResponse>>> AddMilestoneAsync(
        Guid id, MilestoneRequest request, TrackerDb db, CancellationToken cancel)
    {
        var checks = new Checks()
            .Text(request.Title, "title", 200)
            .Require(request.DueOn is not null, "dueOn", "date.required");
        if (checks.Failed)
        {
            return checks.Response();
        }

        if (!await db.Activities.AnyAsync(a => a.Id == id, cancel))
        {
            return Failures.NotFound();
        }

        db.Milestones.Add(new Milestone { ActivityId = id, Title = request.Title!.Trim(), DueOn = request.DueOn!.Value });
        await db.SaveChangesAsync(cancel);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound<ErrorResponse>>> ReachMilestoneAsync(
        Guid id, Guid milestoneId, TrackerDb db, Calendar calendar, CancellationToken cancel)
    {
        var milestone = await db.Milestones.SingleOrDefaultAsync(m => m.Id == milestoneId && m.ActivityId == id, cancel);
        if (milestone is null)
        {
            return Failures.NotFound();
        }

        milestone.ReachedOn ??= calendar.Today;
        await db.SaveChangesAsync(cancel);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, BadRequest<ErrorResponse>, NotFound<ErrorResponse>>> AddResultAsync(
        Guid id, ResultRequest request, TrackerDb db, CancellationToken cancel)
    {
        var checks = new Checks()
            .Text(request.Text, "text", 1000)
            .Require(request.Date is not null, "date", "date.required");
        if (checks.Failed)
        {
            return checks.Response();
        }

        if (!await db.Activities.AnyAsync(a => a.Id == id, cancel))
        {
            return Failures.NotFound();
        }

        db.Results.Add(new ActivityResult { ActivityId = id, Text = request.Text!.Trim(), Date = request.Date!.Value });
        await db.SaveChangesAsync(cancel);
        return TypedResults.NoContent();
    }

    private static Task<Activity?> FindAsync(TrackerDb db, Guid id, CancellationToken cancel) =>
        db.Activities.Include(a => a.Milestones).Include(a => a.Results).SingleOrDefaultAsync(a => a.Id == id, cancel);

    private static async Task<Checks> CheckAsync(ActivityRequest request, PersonDirectory people, CancellationToken cancel)
    {
        var checks = new Checks()
            .Text(request.Title, "title", 200)
            .Require((request.Description?.Length ?? 0) <= 4000, "description", "text.tooLong")
            .Require(request.StartsOn is not null, "startsOn", "date.required")
            .Require(request.EndsOn is not null, "endsOn", "date.required")
            .Require(request.EndsOn is null || request.StartsOn is null || request.EndsOn >= request.StartsOn, "endsOn", "date.endBeforeStart")
            .Require(request.Progress is >= 0 and <= 100, "progress", "progress.range")
            .Require(request.AccountableId is not null, "accountableId", "person.required")
            .Require((request.Links ?? []).All(IsWebLink), "links", "link.invalid");
        List<Guid> named = [.. request.ContributorIds ?? []];
        if (!await people.AllExistAsync(named, cancel))
        {
            checks.Require(false, "contributorIds", "person.unknown");
        }

        if (request.AccountableId is { } accountable && !await people.AllExistAsync([accountable], cancel))
        {
            checks.Require(false, "accountableId", "person.unknown");
        }

        return checks;
    }

    /// <summary>Only web addresses. Others, such as javascript:, could run code in the browser.</summary>
    private static bool IsWebLink(string link) =>
        link.Length <= 2000 && Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme is "https" or "http");

    private static void Apply(ActivityRequest request, Activity activity)
    {
        activity.Title = request.Title!.Trim();
        activity.Description = request.Description?.Trim() ?? "";
        activity.Stream = request.Stream;
        activity.State = request.State;
        activity.StartsOn = request.StartsOn!.Value;
        activity.EndsOn = request.EndsOn!.Value;
        activity.Progress = request.Progress!.Value;
        activity.AccountableId = request.AccountableId!.Value;
        activity.ContributorIds = [.. (request.ContributorIds ?? []).Distinct().Where(id => id != request.AccountableId)];
        activity.Links = [.. request.Links ?? []];
    }

    private static PersonResponse Named(Guid id, IReadOnlyDictionary<Guid, string> names) =>
        new(id, names.GetValueOrDefault(id, "?"));

    private static async Task<ActivityResponse> ResponseAsync(
        Activity a, PersonDirectory people, Calendar calendar, CancellationToken cancel)
    {
        var names = await people.NamesAsync(cancel);
        return new ActivityResponse(
            a.Id, a.Title, a.Description, a.Stream, a.State, a.StartsOn, a.EndsOn, a.Progress,
            Named(a.AccountableId, names),
            [.. a.ContributorIds.Select(id => Named(id, names)).OrderBy(p => p.Name, StringComparer.Ordinal)],
            a.Links,
            [.. a.Milestones.OrderBy(m => m.DueOn).Select(m => new MilestoneResponse(
                m.Id, m.Title, m.DueOn, m.ReachedOn, m.ReachedOn is null && m.DueOn < calendar.Today))],
            [.. a.Results.OrderByDescending(r => r.Date).ThenByDescending(r => r.Id).Select(r => new ResultResponse(r.Id, r.Text, r.Date))],
            a.Version);
    }
}
