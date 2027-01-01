using System.ClientModel;
using System.Text.Json.Nodes;
using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;

// The client for endpoints of hosted agents is marked as experimental in Azure.AI.Projects 3.1.0.
#pragma warning disable AAIP002

namespace Factory.Core;

/// <summary>Starts an agent in the background, so that the chat of the line manager does not have to wait.</summary>
public interface IAgentStarter
{
    Task<string> StartAsync(string agent, string task, CancellationToken stop);
    Task<string> StatusAsync(string agent, string run, CancellationToken stop);
}

/// <summary>Calls the endpoint that Foundry gives every hosted agent.</summary>
public sealed class FoundryAgents(AIProjectClient project) : IAgentStarter
{
    public async Task<string> StartAsync(string agent, string task, CancellationToken stop) =>
        (await CreateAsync(agent, task, background: true, stop))["id"]!.GetValue<string>();

    public async Task<string> StatusAsync(string agent, string run, CancellationToken stop)
    {
        var result = Parse(await Client(agent).GetResponseAsync(run, null, null, null, null, new() { CancellationToken = stop }));
        return Status(result);
    }

    /// <summary>Waits for the answer. Only for short questions.</summary>
    public async Task<string> AskAsync(string agent, string question, CancellationToken stop = default)
    {
        var result = await CreateAsync(agent, question, background: false, stop);
        var text = string.Join('\n', (result["output"]?.AsArray() ?? [])
            .SelectMany(o => o?["content"]?.AsArray() ?? []).Select(c => c?["text"]?.ToString()).Where(t => t is not null));
        return text.Length > 0 ? text : Status(result);
    }

    private static string Status(JsonNode result)
    {
        var status = result["status"]?.GetValue<string>() ?? "unknown";
        return result["error"]?["message"]?.GetValue<string>() is { } error ? $"{status}: {error}" : status;
    }

    private async Task<JsonNode> CreateAsync(string agent, string input, bool background, CancellationToken stop)
    {
        var body = new JsonObject { ["input"] = input, ["background"] = background, ["store"] = true };
        return Parse(await Client(agent).CreateResponseAsync(
            BinaryContent.Create(BinaryData.FromString(body.ToJsonString())), new() { CancellationToken = stop }));
    }

    private ProjectResponsesClient Client(string agent) =>
        project.ProjectOpenAIClient.GetProjectResponsesClientForAgentEndpoint(agent);

    private static JsonNode Parse(ClientResult result) => JsonNode.Parse(result.GetRawResponse().Content)!;
}
