using System.Net;
using System.Net.Http.Json;
using System.Text;
using Tracker.Api.KeyFigures;

namespace Tracker.Api.Tests;

public sealed class KeyFigureTests(TrackerApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static async Task<KeyFigureResponse> TrainedAsync(HttpClient client)
    {
        var activity = await client.ActivityAsync("Prompt training");
        return (await client.ReadAsync<List<KeyFigureResponse>>($"/api/activities/{activity.Id}/key-figures")).Single(k => k.Name == "People trained");
    }

    private static Task<HttpResponseMessage> RecordAsync(HttpClient client, Guid id, decimal? value, decimal? replaces = null, string month = "2027-01") =>
        client.PutAsJsonAsync($"/api/key-figures/{id}/values/{month}", new ValueRequest(value, replaces), Cancel);

    [Fact(DisplayName = "REQ-007-AC1 A lead saves the value of this month")]
    public async Task Record()
    {
        var client = await app.SignInAsync("Mia Muster");
        var id = (await TrainedAsync(client)).Id;
        Assert.Equal(HttpStatusCode.NoContent, (await RecordAsync(client, id, 72.5m)).StatusCode);
        Assert.Equal(new ValueResponse("2027-01", 72.5m, "Mia Muster"), (await TrainedAsync(client)).Values[^1]);
    }

    [Fact(DisplayName = "REQ-007-AC2 A value is replaced only if the lead has seen it")]
    public async Task Replace()
    {
        var client = await app.SignInAsync("Mia Muster");
        var id = (await TrainedAsync(client)).Id;
        await RecordAsync(client, id, 72);

        foreach (decimal? seen in new decimal?[] { null, 70 })
        {
            var refused = await RecordAsync(client, id, 75, seen);
            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            var body = await refused.Content.ReadFromJsonAsync<ValueExistsResponse>(TrackerApp.Json, Cancel);
            Assert.Equal((72m, "value.exists"), (body!.Current, body.Errors.Single().Code));
        }

        Assert.Equal(HttpStatusCode.NoContent, (await RecordAsync(client, id, 75, 72)).StatusCode);
        Assert.Equal(75, (await TrainedAsync(client)).Values.Single(v => v.Month == "2027-01").Value);
    }

    [Fact(DisplayName = "REQ-007-AC2 Two leads at the same moment create one value")]
    public async Task Same_moment()
    {
        var client = await app.SignInAsync("Mia Muster");
        var id = (await TrainedAsync(client)).Id;
        var answers = await Task.WhenAll(Enumerable.Range(1, 8).Select(n => RecordAsync(client, id, n)));
        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory(DisplayName = "REQ-007-AC3 Invalid values are rejected and nothing is saved")]
    [InlineData(null, "2027-01", "value: number.required")]
    [InlineData("72", "2027-02", "month: month.future")]
    [InlineData("72", "January", "month: month.invalid")]
    [InlineData("9000000000", "2027-01", "value: number.range")]
    public async Task Invalid(string? value, string month, string expected)
    {
        var client = await app.SignInAsync("Mia Muster");
        var id = (await TrainedAsync(client)).Id;
        var number = value is null ? (decimal?)null : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        var response = await RecordAsync(client, id, number, null, month);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(expected, await response.ProblemsAsync());
        Assert.Equal(3, (await TrainedAsync(client)).Values.Count);
    }

    [Fact(DisplayName = "REQ-007-AC3 A text is not a value")]
    public async Task Text()
    {
        var client = await app.SignInAsync("Mia Muster");
        var id = (await TrainedAsync(client)).Id;
        using var body = new StringContent("{\"value\":\"many\"}", Encoding.UTF8, "application/json");
        var response = await client.PutAsync($"/api/key-figures/{id}/values/2027-01", body, Cancel);
        Assert.Equal((HttpStatusCode.BadRequest, ": request.invalid"), (response.StatusCode, await response.ProblemsAsync()));
    }

    [Fact(DisplayName = "REQ-006-AC1 REQ-006-AC2 A key figure needs a unit, and a target that differs from the baseline")]
    public async Task Define()
    {
        var client = await app.SignInAsync("Mia Muster");
        var path = $"/api/activities/{(await client.ActivityAsync("Idea workshop")).Id}/key-figures";
        var invalid = await client.PostAsJsonAsync(path, new KeyFigureRequest("Ideas", "", 50, 50), Cancel);
        Assert.Equal("unit: text.required, target: target.sameAsBaseline", await invalid.ProblemsAsync());
        var valid = await client.PostAsJsonAsync(path, new KeyFigureRequest("Ideas", "ideas", 0, 10), Cancel);
        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
        Assert.Equal(2, (await client.ReadAsync<List<KeyFigureResponse>>(path)).Count);
    }

    [Fact]
    public async Task Unknown_key_figures_are_not_found()
    {
        var client = await app.SignInAsync("Mia Muster");
        Assert.Equal(HttpStatusCode.NotFound, (await RecordAsync(client, Guid.NewGuid(), 1)).StatusCode);
    }
}
