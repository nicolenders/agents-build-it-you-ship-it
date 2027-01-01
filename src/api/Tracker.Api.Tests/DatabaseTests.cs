using System.Net;
using Azure.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tracker.Api.Data;

namespace Tracker.Api.Tests;

public sealed class DatabaseTests(TrackerApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_migration_has_a_way_back()
    {
        var connection = new NpgsqlConnectionStringBuilder(app.ConnectionString) { Database = "way_back" }.ConnectionString;
        await using var db = new TrackerDb(new DbContextOptionsBuilder<TrackerDb>().UseNpgsql(connection).Options);
        var migrator = db.GetService<IMigrator>();

        await migrator.MigrateAsync(cancellationToken: Cancel);
        Assert.False(await db.People.AnyAsync(Cancel));
        await migrator.MigrateAsync(Migration.InitialDatabase, Cancel);
        var tables = await db.Database.SqlQuery<string>($"SELECT tablename AS \"Value\" FROM pg_tables WHERE schemaname = 'public'").ToListAsync(Cancel);
        Assert.Equal(["__EFMigrationsHistory"], tables);
        await migrator.MigrateAsync(cancellationToken: Cancel);
    }

    [Fact(DisplayName = "SEC-002 A sign-in is still valid after a restart")]
    public async Task Sign_in_survives_a_restart()
    {
        var client = await app.SignInAsync("Mia Muster");
        using var signIn = new HttpRequestMessage(HttpMethod.Post, "/api/demo/session");
        var people = await client.ReadAsync<List<People.PersonResponse>>("/api/people");
        signIn.Content = System.Net.Http.Json.JsonContent.Create(new Access.SignInRequest(people[0].Id));
        var cookie = (await client.SendAsync(signIn, Cancel)).Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        // The same clock as the first copy, or the cookie would have expired.
        await using var second = Copy(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new TrackerApp.FixedTime())));
        var other = second.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        other.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/session", Cancel)).StatusCode);
    }

    [Fact]
    public async Task With_a_managed_identity_a_token_takes_the_place_of_the_password()
    {
        var connection = new NpgsqlConnectionStringBuilder(app.ConnectionString);
        var password = connection.Password!;
        connection.Password = null;
        await using var azure = Copy(builder => builder
            .UseSetting("ConnectionStrings:Tracker", connection.ConnectionString)
            .UseSetting("Database:ManagedIdentityClientId", "any")
            .ConfigureTestServices(services => services.AddSingleton<TokenCredential>(new FakeCredential(password))));
        Assert.Equal(HttpStatusCode.OK, (await azure.CreateClient().GetAsync("/health/ready", Cancel)).StatusCode);
    }

    private WebApplicationFactory<Program> Copy(Action<IWebHostBuilder>? change = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production").UseSetting("ConnectionStrings:Tracker", app.ConnectionString);
            change?.Invoke(builder);
        });

    /// <summary>The test database does not know Azure, so the token is its real password.</summary>
    private sealed class FakeCredential(string token) : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            new(token, DateTimeOffset.MaxValue);

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }
}
