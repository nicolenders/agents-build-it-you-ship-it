using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tracker.Api.Access;
using Tracker.Api.Activities;
using Tracker.Api.Data;
using Tracker.Api.People;
using Tracker.Api.Common;

namespace Tracker.Api.KeyFigures;

public sealed class KeyFigure
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid ActivityId { get; init; }
    public required string Name { get; set; }
    public required string Unit { get; set; }
    public required decimal Baseline { get; set; }
    public required decimal Target { get; set; }
    public List<MonthlyValue> Values { get; } = [];
}

public sealed class MonthlyValue
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid KeyFigureId { get; init; }

    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }
    public required decimal Value { get; set; }
    public required Guid RecordedById { get; set; }
}

public sealed record KeyFigureRequest(string? Name, string? Unit, decimal? Baseline, decimal? Target);

/// <param name="Value">The new value.</param>
/// <param name="Replaces">The old value that the user has seen and agreed to replace.</param>
public sealed record ValueRequest(decimal? Value, decimal? Replaces);

public sealed record ValueResponse(string Month, decimal Value, string RecordedBy);

public sealed record KeyFigureResponse(
    Guid Id,
    Guid ActivityId,
    string ActivityTitle,
    string Name,
    string Unit,
    decimal Baseline,
    decimal Target,
    IReadOnlyList<ValueResponse> Values);

public sealed record ValueExistsResponse(IReadOnlyList<Problem> Errors, decimal Current);

public static class KeyFigureEndpoints
{
    /// <summary>Values are stored with four decimals. Larger numbers are typing errors.</summary>
    private const decimal Largest = 1_000_000_000;

    public static void MapKeyFigures(this IEndpointRouteBuilder api)
    {
        api.MapGet("/activities/{activityId:guid}/key-figures", ListAsync).WithName("ListKeyFigures");
        api.MapGet("/key-figures/{id:guid}", GetAsync).WithName("GetKeyFigure");

        var leading = api.MapGroup("").RequireAuthorization(AccessRules.IsLead);
        leading.MapPost("/activities/{activityId:guid}/key-figures", CreateAsync).WithName("CreateKeyFigure");
        leading.MapPut("/key-figures/{id:guid}/values/{month}", RecordAsync).WithName("RecordValue");
    }

    private static async Task<Results<Ok<List<KeyFigureResponse>>, NotFound<ErrorResponse>>> ListAsync(
        Guid activityId, TrackerDb db, ActivityDirectory activities, PersonDirectory people, CancellationToken cancel)
    {
        if (await activities.TitleAsync(activityId, cancel) is not { } title)
        {
            return Failures.NotFound();
        }

        var names = await people.NamesAsync(cancel);
        var found = await db.KeyFigures.AsNoTracking().Include(k => k.Values)
            .Where(k => k.ActivityId == activityId).OrderBy(k => k.Name).ToListAsync(cancel);
        return TypedResults.Ok(found.ConvertAll(k => Response(k, title, names)));
    }

    private static async Task<Results<Ok<KeyFigureResponse>, NotFound<ErrorResponse>>> GetAsync(
        Guid id, TrackerDb db, ActivityDirectory activities, PersonDirectory people, CancellationToken cancel)
    {
        var found = await db.KeyFigures.AsNoTracking().Include(k => k.Values).SingleOrDefaultAsync(k => k.Id == id, cancel);
        if (found is null)
        {
            return Failures.NotFound();
        }

        var title = await activities.TitleAsync(found.ActivityId, cancel);
        return TypedResults.Ok(Response(found, title ?? "", await people.NamesAsync(cancel)));
    }

    private static async Task<Results<Created<KeyFigureResponse>, BadRequest<ErrorResponse>, NotFound<ErrorResponse>>> CreateAsync(
        Guid activityId, KeyFigureRequest request, TrackerDb db, ActivityDirectory activities, CancellationToken cancel)
    {
        var checks = new Checks()
            .Text(request.Name, "name", 200)
            .Text(request.Unit, "unit", 20)
            .Require(request.Baseline is not null, "baseline", "number.required")
            .Require(InRange(request.Baseline), "baseline", "number.range")
            .Require(request.Target is not null, "target", "number.required")
            .Require(InRange(request.Target), "target", "number.range")
            .Require(request.Baseline != request.Target, "target", "target.sameAsBaseline");
        if (checks.Failed)
        {
            return checks.Response();
        }

        if (await activities.TitleAsync(activityId, cancel) is not { } title)
        {
            return Failures.NotFound();
        }

        var created = new KeyFigure
        {
            ActivityId = activityId,
            Name = request.Name!.Trim(),
            Unit = request.Unit!.Trim(),
            Baseline = request.Baseline!.Value,
            Target = request.Target!.Value,
        };
        db.KeyFigures.Add(created);
        await db.SaveChangesAsync(cancel);
        return TypedResults.Created($"/api/key-figures/{created.Id}", Response(created, title, new Dictionary<Guid, string>()));
    }

    /// <summary>REQ-007: one value per month. An existing value is only replaced if the user has seen it.</summary>
    private static async Task<Results<NoContent, BadRequest<ErrorResponse>, NotFound<ErrorResponse>, Conflict<ValueExistsResponse>>> RecordAsync(
        Guid id, string month, ValueRequest request, TrackerDb db, Calendar calendar, ClaimsPrincipal user, CancellationToken cancel)
    {
        var isMonth = Calendar.TryRead(month, out var first);
        var checks = new Checks()
            .Require(isMonth, "month", "month.invalid")
            .Require(first <= calendar.ThisMonth, "month", "month.future")
            .Require(request.Value is not null, "value", "number.required")
            .Require(InRange(request.Value), "value", "number.range");
        if (checks.Failed)
        {
            return checks.Response();
        }

        if (!await db.KeyFigures.AnyAsync(k => k.Id == id, cancel))
        {
            return Failures.NotFound();
        }

        var value = decimal.Round(request.Value!.Value, 4);
        if (request.Replaces is { } seen)
        {
            // One statement, so that two people cannot replace the same value without noticing.
            var replaced = await db.Values
                .Where(v => v.KeyFigureId == id && v.Month == first && v.Value == seen)
                .ExecuteUpdateAsync(set => set.SetProperty(v => v.Value, value).SetProperty(v => v.RecordedById, user.PersonId()), cancel);
            if (replaced == 1)
            {
                return TypedResults.NoContent();
            }
        }

        if (await CurrentAsync(db, id, first, cancel) is { } current)
        {
            return Exists(current);
        }

        db.Values.Add(new MonthlyValue { KeyFigureId = id, Month = first, Value = value, RecordedById = user.PersonId() });
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Exists((await CurrentAsync(db, id, first, cancel))!.Value);
        }

        return TypedResults.NoContent();
    }

    private static Conflict<ValueExistsResponse> Exists(decimal current) =>
        TypedResults.Conflict(new ValueExistsResponse([new Problem("value", "value.exists")], current));

    private static Task<decimal?> CurrentAsync(TrackerDb db, Guid id, DateOnly month, CancellationToken cancel) =>
        db.Values.AsNoTracking().Where(v => v.KeyFigureId == id && v.Month == month)
            .Select(v => (decimal?)v.Value).SingleOrDefaultAsync(cancel);

    private static bool InRange(decimal? value) => value is null || decimal.Abs(value.Value) <= Largest;

    private static KeyFigureResponse Response(KeyFigure k, string title, IReadOnlyDictionary<Guid, string> names) =>
        new(k.Id, k.ActivityId, title, k.Name, k.Unit, k.Baseline, k.Target,
            [.. k.Values.OrderBy(v => v.Month).Select(v => new ValueResponse(
                Calendar.Write(v.Month), v.Value, names.GetValueOrDefault(v.RecordedById, "?")))]);
}
