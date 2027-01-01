using System.Net;
using System.Net.Http.Json;
using Tracker.Api.Activities;
using Tracker.Api.People;

namespace Tracker.Api.Tests;

public sealed class ActivityTests(TrackerApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static ActivityRequest Request(ActivityResponse a) => new(
        a.Title, a.Description, a.Stream, a.State, a.StartsOn, a.EndsOn, a.Progress, a.Accountable.Id,
        [.. a.Contributors.Select(c => c.Id)], a.Links, a.Version);

    [Fact(DisplayName = "REQ-002-AC1 A contributor creates an activity")]
    public async Task Create()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var template = Request(await client.ActivityAsync("Prompt training"));
        var response = await client.PostAsJsonAsync("/api/activities", template with { Title = "  New  " }, TrackerApp.Json, Cancel);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await client.ActivityAsync("New");
        Assert.Equal("Mia Muster", created.Accountable.Name);
        Assert.Equal(["Lars Entwurf", "Tom Beispiel"], created.Contributors.Select(c => c.Name));
    }

    [Fact(DisplayName = "REQ-002-AC2 REQ-004-AC2 A contributor changes every field")]
    public async Task Update()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var before = await client.ActivityAsync("Prompt training");
        var people = await client.ReadAsync<List<PersonResponse>>("/api/people");
        var tom = people.Single(p => p.Name == "Tom Beispiel").Id;
        var change = new ActivityRequest(
            "Changed", "Text", Workstream.Tools, ActivityState.Done, new(2026, 1, 1), new(2026, 1, 1), 100, tom, [tom], ["https://example.com/a"], before.Version);
        var response = await client.PutAsJsonAsync($"/api/activities/{before.Id}", change, TrackerApp.Json, Cancel);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await client.ActivityAsync("Changed");
        Assert.Equal(
            ("Text", Workstream.Tools, ActivityState.Done, 100, "Tom Beispiel", "https://example.com/a"),
            (after.Description, after.Stream, after.State, after.Progress, after.Accountable.Name, after.Links.Single()));
        // The accountable person is not listed as a contributor as well.
        Assert.Empty(after.Contributors);
    }

    [Fact(DisplayName = "REQ-002-AC3 REQ-004-AC3 Invalid activities are rejected with all problems")]
    public async Task Invalid()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var activity = await client.ActivityAsync("Prompt training");
        var invalid = Request(activity) with { Title = " ", EndsOn = activity.StartsOn.AddDays(-1), AccountableId = null, Progress = 101, Links = ["javascript:alert(1)"] };
        var response = await client.PutAsJsonAsync($"/api/activities/{activity.Id}", invalid, TrackerApp.Json, Cancel);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "title: text.required, endsOn: date.endBeforeStart, progress: progress.range, accountableId: person.required, links: link.invalid",
            await response.ProblemsAsync());
        Assert.Equal(activity.Version, (await client.ActivityAsync("Prompt training")).Version);
    }

    [Fact]
    public async Task Unknown_people_are_rejected()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var activity = await client.ActivityAsync("Prompt training");
        var invalid = Request(activity) with { AccountableId = Guid.NewGuid(), ContributorIds = [Guid.NewGuid()] };
        var response = await client.PutAsJsonAsync($"/api/activities/{activity.Id}", invalid, TrackerApp.Json, Cancel);
        Assert.Equal("contributorIds: person.unknown, accountableId: person.unknown", await response.ProblemsAsync());
    }

    [Fact]
    public async Task Nobody_overwrites_the_work_of_somebody_else()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var activity = await client.ActivityAsync("Prompt training");
        var path = $"/api/activities/{activity.Id}";
        (await client.PutAsJsonAsync(path, Request(activity) with { Progress = 50 }, TrackerApp.Json, Cancel)).EnsureSuccessStatusCode();
        var second = await client.PutAsJsonAsync(path, Request(activity) with { Progress = 60 }, TrackerApp.Json, Cancel);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(50, (await client.ActivityAsync("Prompt training")).Progress);
    }

    [Fact(DisplayName = "REQ-003-AC1 REQ-003-AC2 A milestone is added and reached")]
    public async Task Milestones()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var activity = await client.ActivityAsync("Idea workshop");
        var path = $"/api/activities/{activity.Id}/milestones";
        (await client.PostAsJsonAsync(path, new MilestoneRequest("First ideas", new(2026, 12, 30)), Cancel)).EnsureSuccessStatusCode();
        var added = (await client.ActivityAsync("Idea workshop")).Milestones.Single();
        Assert.True(added.Overdue);
        (await client.PutAsync($"{path}/{added.Id}/reached", null, Cancel)).EnsureSuccessStatusCode();
        var reached = (await client.ActivityAsync("Idea workshop")).Milestones.Single();
        Assert.Equal((new DateOnly(2027, 1, 1), false), (reached.ReachedOn, reached.Overdue));
    }

    [Fact(DisplayName = "REQ-003-AC3 Only late milestones are overdue")]
    public async Task Overdue()
    {
        var client = await app.SignInAsync("Vera Vorlage");
        Assert.True((await client.ActivityAsync("Meeting summaries pilot")).Milestones.Single(m => m.Title == "Pilot finished").Overdue);
        Assert.All((await client.ActivityAsync("Prompt training")).Milestones, m => Assert.False(m.Overdue));
    }

    [Fact(DisplayName = "REQ-010-AC1 REQ-010-AC2 REQ-010-AC3 Results need a text, the newest comes first")]
    public async Task ActivityResults()
    {
        var client = await app.SignInAsync("Tom Beispiel");
        var path = $"/api/activities/{(await client.ActivityAsync("Prompt training")).Id}/results";
        var missing = await client.PostAsJsonAsync(path, new ResultRequest("", null), Cancel);
        Assert.Equal("text: text.required, date: date.required", await missing.ProblemsAsync());
        (await client.PostAsJsonAsync(path, new ResultRequest("Newest", new(2027, 1, 1)), Cancel)).EnsureSuccessStatusCode();
        var results = (await client.ActivityAsync("Prompt training")).Results;
        Assert.Equal(3, results.Count);
        Assert.Equal("Newest", results[0].Text);
    }

    [Fact(DisplayName = "REQ-009-AC2 Filters can be combined")]
    public async Task Filters()
    {
        var client = await app.SignInAsync("Vera Vorlage");
        var lars = (await client.ReadAsync<List<PersonResponse>>("/api/people")).Single(p => p.Name == "Lars Entwurf").Id;
        Assert.Equal(6, (await client.ReadAsync<List<ActivitySummary>>("/api/activities")).Count);
        Assert.Equal("Prompt training", (await client.ReadAsync<List<ActivitySummary>>("/api/activities?stream=Training&state=Active")).Single().Title);
        Assert.Equal("Learning videos", (await client.ReadAsync<List<ActivitySummary>>($"/api/activities?stream=Training&personId={lars}")).Single().Title);
    }
}
