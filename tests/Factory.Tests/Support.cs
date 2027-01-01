using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Azure.Core;
using Factory.Core;

namespace Factory.Tests;

public static class Repo
{
    public static readonly string Root = Factory.Cli.Commands.FindRoot(AppContext.BaseDirectory);
    public static string At(string path) => Path.Combine(Root, path);
    public static string Text(string path) => File.ReadAllText(At(path));
    /// <summary>A Python with the packages of template/factory/requirements-dev.txt.</summary>
    public static readonly string Python = Environment.GetEnvironmentVariable("FACTORY_TEST_PYTHON") ?? "python3";
}

public sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("factory-test-").FullName;
    public string At(string name) => System.IO.Path.Combine(Path, name);
    public void Dispose() => Directory.Delete(Path, recursive: true);
}

/// <summary>Keeps branches, pull requests and files in memory and answers like Azure DevOps.</summary>
public sealed class FakeDevOps : HttpMessageHandler
{
    public static readonly DevOpsTarget Target = new("org", "My Project", "product");
    public const string Main = "1111111111111111111111111111111111111111";

    public Dictionary<string, string> Files { get; } = [];
    public HashSet<string> Branches { get; } = [];
    public List<(int Id, string Branch, string Status, bool Draft)> Requests { get; } = [];
    public List<(string Method, string Path, JsonNode? Body)> Calls { get; } = [];
    public Func<HttpRequestMessage, HttpResponseMessage?> Other { get; set; } = _ => null;

    public AzureDevOps Client => new(new HttpClient(this), DelegatedTokenCredential.Create((_, _) => new("token", DateTimeOffset.MaxValue)), Target);

    public static HttpResponseMessage Json(JsonNode node, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(node.ToJsonString(), Encoding.UTF8, "application/json") };

    public static JsonObject List(IEnumerable<JsonNode> items) => new() { ["value"] = new JsonArray([.. items]) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        Assert.Equal("Bearer token", request.Headers.Authorization!.ToString());
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(stop));
        var url = Uri.UnescapeDataString(request.RequestUri!.PathAndQuery);
        Calls.Add((request.Method.Method, url, body));
        if (Other(request) is { } answer) return answer;

        const string git = "/org/My Project/_apis/git/repositories/product";
        if (!url.StartsWith(git, StringComparison.Ordinal)) return Json(new JsonObject { ["message"] = "unknown" }, HttpStatusCode.NotFound);
        var path = url[git.Length..];
        if (path.StartsWith("/refs", StringComparison.Ordinal) && request.Method == HttpMethod.Get)
            return Json(List(path.Contains("heads/main")
                ? [new JsonObject { ["name"] = "refs/heads/main", ["objectId"] = Main }]
                : Branches.Select(b => new JsonObject { ["name"] = "refs/heads/" + b, ["objectId"] = Main })));
        if (path.StartsWith("/refs", StringComparison.Ordinal))
        {
            var change = body!.AsArray()[0]!;
            var name = change["name"]!.GetValue<string>()["refs/heads/".Length..];
            var delete = change["newObjectId"]!.GetValue<string>().All(c => c == '0');
            var ok = delete ? Branches.Remove(name) : Branches.Add(name);
            return Json(List([new JsonObject { ["success"] = ok, ["updateStatus"] = ok ? "succeeded" : "staleOldObjectId" }]));
        }
        if (path.StartsWith("/pullrequests", StringComparison.Ordinal) && request.Method == HttpMethod.Get)
            return Json(List(Requests.Select(r => Request(r.Id, r.Branch, r.Status, r.Draft))));
        if (path.StartsWith("/pullrequests", StringComparison.Ordinal) && request.Method == HttpMethod.Post)
        {
            var created = (Requests.Count + 1, body!["sourceRefName"]!.GetValue<string>()[11..], "active", body["isDraft"]!.GetValue<bool>());
            Requests.Add(created);
            return Json(Request(created.Item1, created.Item2, created.Item3, created.Item4));
        }
        if (path.StartsWith("/items?scopePath=/", StringComparison.Ordinal))
        {
            var folder = path["/items?scopePath=/".Length..path.IndexOf('&')] + "/";
            return Json(List(Files.Keys.Where(f => f.StartsWith(folder, StringComparison.Ordinal)).Select(f => new JsonObject { ["path"] = "/" + f })));
        }
        if (path.StartsWith("/items?path=/", StringComparison.Ordinal))
            return Json(new JsonObject { ["content"] = Files[path["/items?path=/".Length..path.IndexOf('&')]] });
        return Json(new JsonObject(), HttpStatusCode.NotFound);
    }

    private static JsonObject Request(int id, string branch, string status, bool draft) => new()
    {
        ["pullRequestId"] = id, ["sourceRefName"] = "refs/heads/" + branch, ["status"] = status, ["isDraft"] = draft,
        ["title"] = "x", ["createdBy"] = new JsonObject { ["id"] = "a" },
    };

    /// <summary>What a merge leaves behind: a record on main.</summary>
    public void Merge(string agent, int number, string next = "human", string? urgent = null, string id = "REQ-001")
    {
        var folder = $"spec/requirements/{id}-rooms";
        Files[$"{folder}/requirement.md"] = $"---\nid: {id}\ntitle: Free rooms\n---\ntext";
        Files[$"{folder}/records/{number:000}-{agent}.yml"] = $"agent: {agent}\nnext_step: {{agent: {next}, proposal: x}}\nimpact: [{(urgent is null ? "" : $"{{agent: {urgent}, urgency: now, reason: x}}")}]\n";
        Branches.RemoveWhere(b => b.StartsWith($"agent/{agent}/{id}", StringComparison.Ordinal));
    }
}
