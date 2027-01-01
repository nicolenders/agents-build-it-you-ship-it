using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core;

namespace Factory.Core;

/// <summary>An error that the agent or the person can act on. The message is safe to show.</summary>
public sealed class FactoryException(string message, Exception? inner = null) : Exception(message, inner);

public sealed record DevOpsTarget(string Organization, string Project, string Repository)
{
    public string OrganizationUrl => $"https://dev.azure.com/{Uri.EscapeDataString(Organization)}";
    public string ProjectUrl => $"{OrganizationUrl}/{Uri.EscapeDataString(Project)}";
    public string GitUrl => $"{ProjectUrl}/_git/{Uri.EscapeDataString(Repository)}";
    public string PullRequestUrl(int id) => $"{GitUrl}/pullrequest/{id}";
}

public sealed record PullRequest(int Id, string Branch, string Status, bool IsDraft, string Title, string CreatedBy, string Url);

/// <summary>A small client for the few Azure DevOps calls the factory needs.</summary>
public sealed class AzureDevOps(HttpClient http, TokenCredential credential, DevOpsTarget target)
{
    /// <summary>The fixed application id of Azure DevOps in Microsoft Entra ID.</summary>
    public const string Scope = "499b84ac-1321-427f-aa17-267ca6975798/.default";
    private const string Version = "7.1";

    public DevOpsTarget Target => target;

    public async Task<string> TokenAsync(CancellationToken stop = default) =>
        (await credential.GetTokenAsync(new([Scope]), stop)).Token;

    private string Repo(string path) =>
        $"{target.ProjectUrl}/_apis/git/repositories/{Uri.EscapeDataString(target.Repository)}{path}";

    public async Task<JsonNode> SendAsync(
        HttpMethod method, string url, JsonNode? body = null, string version = Version,
        string contentType = "application/json", CancellationToken stop = default)
    {
        url += (url.Contains('?') ? '&' : '?') + "api-version=" + version;
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(stop));
        request.Headers.Accept.Add(new("application/json"));
        if (body is not null) request.Content = JsonContent.Create(body, new MediaTypeHeaderValue(contentType));
        using var response = await http.SendAsync(request, stop);
        var text = await response.Content.ReadAsStringAsync(stop);
        // Azure DevOps answers a missing sign-in with a page, either as 203 or as a redirect.
        var page = response.StatusCode is HttpStatusCode.NonAuthoritativeInformation or HttpStatusCode.Redirect
            or HttpStatusCode.Unauthorized;
        if (page)
            throw new FactoryException(
                "Azure DevOps does not accept this identity. See docs/SIGN-IN.md in the factory branch.");
        if (!response.IsSuccessStatusCode)
            throw new FactoryException(
                $"Azure DevOps answered {(int)response.StatusCode} to {method} {new Uri(url).AbsolutePath}: {Message(text)}");
        return string.IsNullOrWhiteSpace(text) ? new JsonObject() : JsonNode.Parse(text)!;
    }

    private static string Message(string text)
    {
        try { return JsonNode.Parse(text)?["message"]?.GetValue<string>() ?? "no message"; }
        catch (JsonException) { return "no message"; }
    }

    private async Task<IReadOnlyList<JsonNode>> ListAsync(string url, CancellationToken stop) =>
        [.. (await SendAsync(HttpMethod.Get, url, stop: stop))["value"]!.AsArray().Select(n => n!)];

    // Repository -----------------------------------------------------------------------------

    public async Task<IReadOnlyList<string>> BranchesAsync(CancellationToken stop = default) =>
        [.. (await ListAsync(Repo("/refs?filter=heads/agent/&$top=1000"), stop))
            .Select(r => r["name"]!.GetValue<string>()["refs/heads/".Length..])];

    public async Task<string> MainCommitAsync(CancellationToken stop = default) =>
        (await ListAsync(Repo("/refs?filter=heads/main"), stop))
            .FirstOrDefault(r => r["name"]!.GetValue<string>() == "refs/heads/main")?["objectId"]!.GetValue<string>()
        ?? throw new FactoryException("The repository has no branch main.");

    /// <summary>Creates a branch at main. Azure DevOps lets only one caller win, so this is also a lock.</summary>
    public async Task<bool> CreateBranchAsync(string name, CancellationToken stop = default)
    {
        var result = await SendAsync(HttpMethod.Post, Repo("/refs"), new JsonArray(new JsonObject
        {
            ["name"] = $"refs/heads/{name}",
            ["oldObjectId"] = new string('0', 40),
            ["newObjectId"] = await MainCommitAsync(stop),
        }), stop: stop);
        var update = result["value"]!.AsArray()[0]!;
        if (update["success"]!.GetValue<bool>()) return true;
        var status = update["updateStatus"]?.ToString() ?? "unknown";
        return status is "staleOldObjectId" or "nameConflict"
            ? false
            : throw new FactoryException($"Azure DevOps did not create the branch {name}: {status}.");
    }

    public async Task DeleteBranchAsync(string name, string commit, CancellationToken stop = default) =>
        await SendAsync(HttpMethod.Post, Repo("/refs"), new JsonArray(new JsonObject
        {
            ["name"] = $"refs/heads/{name}",
            ["oldObjectId"] = commit,
            ["newObjectId"] = new string('0', 40),
        }), stop: stop);

    public async Task<IReadOnlyList<string>> FilesOnMainAsync(string folder, CancellationToken stop = default)
    {
        try
        {
            return [.. (await ListAsync(Repo(
                    $"/items?scopePath={Uri.EscapeDataString("/" + folder)}&recursionLevel=Full" +
                    "&versionDescriptor.version=main&versionDescriptor.versionType=branch"), stop))
                .Where(i => i["isFolder"]?.GetValue<bool>() != true)
                .Select(i => i["path"]!.GetValue<string>().TrimStart('/'))];
        }
        catch (FactoryException e) when (e.Message.Contains("answered 404", StringComparison.Ordinal)) { return []; }
    }

    public async Task<string> TextOnMainAsync(string path, CancellationToken stop = default) =>
        (await SendAsync(HttpMethod.Get, Repo(
            $"/items?path={Uri.EscapeDataString("/" + path)}&includeContent=true&$format=json" +
            "&versionDescriptor.version=main&versionDescriptor.versionType=branch"), stop: stop))
        ["content"]?.GetValue<string>() ?? "";

    // Pull requests --------------------------------------------------------------------------

    /// <summary>Newest first. 1,000 are enough, because old ones are only needed to skip their branches.</summary>
    public async Task<IReadOnlyList<PullRequest>> PullRequestsAsync(CancellationToken stop = default) =>
        [.. (await ListAsync(Repo(
                "/pullrequests?searchCriteria.status=all&searchCriteria.targetRefName=refs/heads/main&$top=1000"), stop))
            .Select(Read)];

    public async Task<PullRequest> CreatePullRequestAsync(
        string branch, string title, string description, bool draft, CancellationToken stop = default) =>
        Read(await SendAsync(HttpMethod.Post, Repo("/pullrequests"), new JsonObject
        {
            ["sourceRefName"] = $"refs/heads/{branch}",
            ["targetRefName"] = "refs/heads/main",
            ["title"] = title,
            ["description"] = Shorten(description, 4000), // the limit of Azure DevOps
            ["isDraft"] = draft,
        }, stop: stop));

    public async Task UpdatePullRequestAsync(
        int id, string title, string description, bool draft, CancellationToken stop = default) =>
        await SendAsync(HttpMethod.Patch, Repo($"/pullrequests/{id}"), new JsonObject
        {
            ["title"] = title, ["description"] = Shorten(description, 4000), ["isDraft"] = draft,
        }, stop: stop);

    /// <summary>Comments that people wrote and nobody has resolved.</summary>
    public async Task<IReadOnlyList<string>> OpenCommentsAsync(int id, CancellationToken stop = default)
    {
        var result = new List<string>();
        foreach (var thread in await ListAsync(Repo($"/pullrequests/{id}/threads"), stop))
        {
            if (thread["isDeleted"]?.GetValue<bool>() == true) continue;
            if (thread["status"]?.GetValue<string>() is not ("active" or "pending" or null)) continue;
            var comments = thread["comments"]!.AsArray()
                .Where(c => c!["commentType"]?.GetValue<string>() != "system" && c["isDeleted"]?.GetValue<bool>() != true)
                .Select(c => $"{c!["author"]?["displayName"]}: {c["content"]}").ToList();
            if (comments.Count == 0) continue;
            var place = thread["threadContext"]?["filePath"]?.GetValue<string>();
            result.Add((place is null ? "" : $"[{place}] ") + string.Join("\n  ", comments));
        }
        return result;
    }

    /// <summary>The last pipeline run of a pull request, with the end of the log of every failed step.</summary>
    public async Task<string> PipelineResultAsync(int id, CancellationToken stop = default)
    {
        var builds = await ListAsync($"{target.ProjectUrl}/_apis/build/builds" +
            $"?branchName=refs/pull/{id}/merge&queryOrder=queueTimeDescending&$top=1", stop);
        if (builds.Count == 0) return "No pipeline has run for this pull request yet.";
        var build = builds[0];
        var buildId = build["id"]!.GetValue<int>();
        if (build["status"]!.GetValue<string>() != "completed") return $"The pipeline is {build["status"]}. Ask again later.";
        if (build["result"]!.GetValue<string>() == "succeeded") return "All checks of the last run passed.";

        var timeline = await SendAsync(
            HttpMethod.Get, $"{target.ProjectUrl}/_apis/build/builds/{buildId}/timeline", stop: stop);
        var report = new List<string> { $"The last run ended with '{build["result"]}'. Failed steps:" };
        var failed = timeline["records"]!.AsArray()
            .Where(r => r!["type"]?.GetValue<string>() == "Task" && r["result"]?.GetValue<string>() == "failed");
        foreach (var step in failed.Take(5))
        {
            var log = step!["log"]?["id"] is { } logId
                ? string.Join('\n', (await SendAsync(HttpMethod.Get,
                        $"{target.ProjectUrl}/_apis/build/builds/{buildId}/logs/{logId}", stop: stop))
                    ["value"]!.AsArray().Select(l => l!.GetValue<string>()))
                : "no log";
            report.Add($"## {step["name"]}\n{End(log, 4000)}");
        }
        return string.Join("\n\n", report);
    }

    // Azure Boards ---------------------------------------------------------------------------

    /// <summary>Title, description and criteria. Names of people are left out on purpose.</summary>
    public async Task<string> WorkItemAsync(int id, CancellationToken stop = default)
    {
        var item = await SendAsync(HttpMethod.Get, $"{target.ProjectUrl}/_apis/wit/workitems/{id}", stop: stop);
        string Field(string name) => item["fields"]?[name]?.ToString() ?? "no data";
        return $"""
            Work item {id.ToString(CultureInfo.InvariantCulture)} ({Field("System.WorkItemType")}, {Field("System.State")})
            Title: {Field("System.Title")}
            Description: {Shorten(Field("System.Description"), 20_000)}
            Acceptance criteria: {Shorten(Field("Microsoft.VSTS.Common.AcceptanceCriteria"), 20_000)}
            Address: {target.ProjectUrl}/_workitems/edit/{id}
            """;
    }

    private PullRequest Read(JsonNode n)
    {
        var id = n["pullRequestId"]!.GetValue<int>();
        var branch = n["sourceRefName"]!.GetValue<string>();
        return new(id, branch.StartsWith("refs/heads/", StringComparison.Ordinal) ? branch[11..] : branch,
            n["status"]!.GetValue<string>(), n["isDraft"]?.GetValue<bool>() ?? false, n["title"]?.GetValue<string>() ?? "",
            n["createdBy"]?["id"]?.GetValue<string>() ?? "", target.PullRequestUrl(id));
    }

    public static string Shorten(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";
    public static string End(string text, int length) => text.Length <= length ? text : "…" + text[^(length - 1)..];
}
