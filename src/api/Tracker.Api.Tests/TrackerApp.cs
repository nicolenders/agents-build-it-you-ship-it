using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Tracker.Api.Access;
using Tracker.Api.Activities;
using Tracker.Api.Common;
using Tracker.Api.Tests;

[assembly: AssemblyFixture(typeof(TrackerApp))]
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Tracker.Api.Tests;

/// <summary>The real application with a real PostgreSQL in a container.</summary>
public sealed class TrackerApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Early on 1 January in Berlin, but still December in UTC.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 31, 23, 30, 0, TimeSpan.Zero);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public string ConnectionString => _database.GetConnectionString();

    public async ValueTask InitializeAsync() => await _database.StartAsync(TestContext.Current.CancellationToken);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Tracker", ConnectionString);
        builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(new FixedTime()));
    }

    /// <summary>A client with fresh demo data, signed in as the person with this name.</summary>
    public async Task<HttpClient> SignInAsync(string name)
    {
        var client = CreateClient();
        using var reset = new HttpRequestMessage(HttpMethod.Post, "/api/demo/reset") { Headers = { { "X-Demo-Reset", "yes" } } };
        (await client.SendAsync(reset)).EnsureSuccessStatusCode();
        var people = await client.ReadAsync<List<DemoPersonResponse>>("/api/demo/people");
        var response = await client.PostAsJsonAsync("/api/demo/session", new SignInRequest(people.Single(p => p.Name == name).Id));
        response.EnsureSuccessStatusCode();
        return client;
    }

    internal sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

internal static class ClientExtensions
{
    public static async Task<T> ReadAsync<T>(this HttpClient client, string path) =>
        (await client.GetFromJsonAsync<T>(path, TrackerApp.Json))!;

    public static async Task<ActivityResponse> ActivityAsync(this HttpClient client, string title)
    {
        var all = await client.ReadAsync<List<ActivitySummary>>("/api/activities");
        return await client.ReadAsync<ActivityResponse>($"/api/activities/{all.Single(a => a.Title == title).Id}");
    }

    public static async Task<string> ProblemsAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(TrackerApp.Json);
        return string.Join(", ", body!.Errors.Select(e => $"{e.Field}: {e.Code}"));
    }
}
