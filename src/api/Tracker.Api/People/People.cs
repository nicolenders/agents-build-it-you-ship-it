using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;

namespace Tracker.Api.People;

public enum Role
{
    Viewer,
    Contributor,
    Lead,
}

public sealed class Person
{
    public required Guid Id { get; init; }
    public required string Name { get; set; }
    public required Role Role { get; set; }
}

public sealed record PersonResponse(Guid Id, string Name);

/// <summary>The way other topics read people. They do not use the table, see ADR-001.</summary>
public sealed class PersonDirectory(TrackerDb db)
{
    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(CancellationToken cancel) =>
        await db.People.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Name, cancel);

    public async Task<bool> AllExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancel) =>
        await db.People.CountAsync(p => ids.Contains(p.Id), cancel) == ids.Distinct().Count();
}

public static class PeopleEndpoints
{
    public static void MapPeople(this IEndpointRouteBuilder api) =>
        api.MapGet("/people", async (TrackerDb db, CancellationToken cancel) =>
            await db.People.OrderBy(p => p.Name).Select(p => new PersonResponse(p.Id, p.Name)).ToListAsync(cancel))
            .WithName("ListPeople");
}
