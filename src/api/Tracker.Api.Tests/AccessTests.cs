using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Tracker.Api.Access;
using Tracker.Api.People;

namespace Tracker.Api.Tests;

public sealed class AccessTests(TrackerApp app)
{
    [Fact(DisplayName = "REQ-001-AC1 A chosen person is signed in with their role")]
    public async Task Sign_in()
    {
        var client = await app.SignInAsync("Mia Muster");
        var session = await client.ReadAsync<SessionResponse>("/api/session");
        Assert.Equal(("Mia Muster", Role.Lead), (session.Name, session.Role));
        // It is already January in the time zone of the organisation.
        Assert.Equal((new DateOnly(2027, 1, 1), "2027-01"), (session.Today, session.ThisMonth));
    }

    [Theory(DisplayName = "REQ-001-AC2 Without a sign-in, no project data is shown")]
    [InlineData("/api/session")]
    [InlineData("/api/people")]
    [InlineData("/api/activities")]
    public async Task No_data_without_sign_in(string path)
    {
        var response = await app.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(": access.signInRequired", await response.ProblemsAsync());
    }

    [Theory(DisplayName = "REQ-001-AC3 The API rejects changes by roles that may only read")]
    [InlineData("Vera Vorlage", "POST", "/api/activities")]
    [InlineData("Vera Vorlage", "PUT", "/api/activities/{0}")]
    [InlineData("Vera Vorlage", "POST", "/api/activities/{0}/milestones")]
    [InlineData("Vera Vorlage", "PUT", "/api/activities/{0}/milestones/{0}/reached")]
    [InlineData("Vera Vorlage", "POST", "/api/activities/{0}/results")]
    [InlineData("Vera Vorlage", "POST", "/api/activities/{0}/key-figures")]
    [InlineData("Vera Vorlage", "PUT", "/api/key-figures/{0}/values/2027-01")]
    [InlineData("Tom Beispiel", "POST", "/api/activities/{0}/key-figures")]
    [InlineData("Tom Beispiel", "PUT", "/api/key-figures/{0}/values/2027-01")]
    public async Task Roles_are_enforced(string person, string method, string path)
    {
        var client = await app.SignInAsync(person);
        using var request = new HttpRequestMessage(new HttpMethod(method), path.Replace("{0}", Guid.NewGuid().ToString(), StringComparison.Ordinal))
        {
            Content = JsonContent.Create(new { }),
        };
        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(": access.forbidden", await response.ProblemsAsync());
    }

    [Theory(DisplayName = "REQ-001-AC4 The demo sign-in stops the start outside of demo environments")]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void No_demo_sign_in_in_production(string environment)
    {
        using var production = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment(environment).UseSetting("DemoSignIn:Enabled", "true"));
        var error = Assert.Throws<InvalidOperationException>(production.CreateClient);
        Assert.Contains("demo sign-in must not run", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_the_demo_sign_in_its_endpoints_do_not_exist()
    {
        await using var production = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production").UseSetting("ConnectionStrings:Tracker", app.ConnectionString));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/demo/reset") { Headers = { { "X-Demo-Reset", "yes" } } };
        var response = await production.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_foreign_page_cannot_reset_the_demo_data()
    {
        var response = await app.CreateClient().PostAsync("/api/demo/reset", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_and_security_headers()
    {
        var response = await app.CreateClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }
}
