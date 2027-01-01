using System.Net;
using System.Text.Json.Nodes;
using Azure.Core;
using Factory.Cli;
using Factory.Core;
using Factory.Host;

namespace Factory.Tests;

public sealed class DevOpsTests
{
    private readonly FakeDevOps fake = new();
    private DevOpsSetup Setup => new(fake.Client, new(TextReader.Null, TextWriter.Null), TimeSpan.Zero);

    [Theory]
    [InlineData(HttpStatusCode.NonAuthoritativeInformation)]
    [InlineData(HttpStatusCode.Redirect)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task A_refused_identity_leads_to_the_guide(HttpStatusCode status)
    {
        fake.Other = _ => new(status) { Content = new StringContent("<html>") };
        var error = await Assert.ThrowsAsync<FactoryException>(() => fake.Client.MainCommitAsync(TestContext.Current.CancellationToken));
        Assert.Contains("docs/SIGN-IN.md", error.Message);
    }

    [Fact]
    public void Policies_need_the_approval_of_exactly_one_person()
    {
        var policies = DevOpsSetup.Policies("repo", 5, "person").ToDictionary(p => p.Type, p => p.Settings);
        Assert.Equal(4, policies.Count);
        Assert.True(policies["Minimum number of reviewers"]["resetOnSourcePush"]!.GetValue<bool>());
        Assert.Equal("person", policies["Required reviewers"]["requiredReviewerIds"]![0]!.GetValue<string>());
        Assert.Equal(0, policies["Build"]["validDuration"]!.GetValue<int>());
        Assert.All(policies.Values, p => Assert.Equal("refs/heads/main", p["scope"]![0]!["refName"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Agents_get_no_right_to_bypass_a_policy()
    {
        string[] names = ["Administer", "GenericRead", "GenericContribute", "ForcePush", "CreateBranch", "CreateTag", "ManageNote", "PolicyExempt",
            "CreateRepository", "DeleteRepository", "RenameRepository", "EditPolicies", "RemoveOthersLocks", "ManagePermissions", "PullRequestContribute", "PullRequestBypassPolicy"];
        fake.Other = r => r.RequestUri!.AbsolutePath switch
        {
            var p when p.EndsWith("/securitynamespaces", StringComparison.Ordinal) => FakeDevOps.Json(FakeDevOps.List([new JsonObject
            {
                ["name"] = "Git Repositories", ["namespaceId"] = "git",
                ["actions"] = new JsonArray([.. names.Select((n, i) => new JsonObject { ["name"] = n, ["bit"] = 1 << i })]),
            }])),
            var p when p.EndsWith("/identities", StringComparison.Ordinal) => FakeDevOps.Json(FakeDevOps.List([new JsonObject { ["descriptor"] = "sid" }])),
            _ => FakeDevOps.Json(new JsonObject()),
        };
        await Setup.PermissionsAsync("p", "r", ["subject"]);
        var body = fake.Calls[^1].Body!;
        var entry = body["accessControlEntries"]![0]!;
        bool In(string field, string name) => (entry[field]!.GetValue<int>() & (1 << Array.IndexOf(names, name))) != 0;
        Assert.Equal("repoV2/p/r", body["token"]!.GetValue<string>());
        Assert.True(In("allow", "GenericContribute") && In("allow", "PullRequestContribute"));
        Assert.All(["PolicyExempt", "PullRequestBypassPolicy", "EditPolicies", "ManagePermissions", "CreateTag"], n => Assert.True(In("deny", n) && !In("allow", n)));
    }

    [Fact]
    public async Task The_pipeline_learns_the_identities_and_keeps_its_other_variables()
    {
        fake.Other = r => FakeDevOps.Json(r.Method == HttpMethod.Get
            ? new JsonObject { ["id"] = 5, ["variables"] = new JsonObject { ["other"] = new JsonObject { ["value"] = "1" } } } : new JsonObject());
        await Setup.IdentitiesAsync(5, new Dictionary<string, string> { ["b-agent"] = "2", ["a-agent"] = "1" });
        var (method, _, body) = fake.Calls[^1];
        Assert.Equal("PUT", method);
        Assert.Equal("a-agent=1;b-agent=2", body!["variables"]!["FACTORY_IDENTITIES"]!["value"]!.GetValue<string>());
        Assert.False(body["variables"]!["FACTORY_IDENTITIES"]!["allowOverride"]!.GetValue<bool>());
        Assert.NotNull(body["variables"]!["other"]);
    }

    [Fact]
    public async Task A_rejected_member_leads_to_the_fallback()
    {
        fake.Other = _ => FakeDevOps.Json(new JsonObject { ["isSuccess"] = false, ["operationResult"] = new JsonObject { ["errors"] = new JsonArray("not supported") } });
        var error = await Assert.ThrowsAsync<FactoryException>(() => Setup.MemberAsync("backend-developer", "id", "p"));
        Assert.Contains("docs/SIGN-IN.md", error.Message);
        Assert.Contains("not supported", error.Message);
    }

    [Fact]
    public void The_sign_in_can_be_exchanged()
    {
        var own = DelegatedTokenCredential.Create((_, _) => default);
        Assert.Same(own, Settings.DevOpsCredential(_ => null, own));
        Assert.IsType<KeyVaultPrincipal>(Settings.DevOpsCredential(n => n switch
        {
            "FACTORY_DEVOPS_SIGN_IN" => "service-principal", "FACTORY_KEY_VAULT" => "https://x.vault.azure.net/", _ => "x",
        }, own));
        Assert.Throws<InvalidOperationException>(() => Settings.DevOpsCredential(_ => "password", own));
    }
}
