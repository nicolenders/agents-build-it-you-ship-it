using Azure.AI.AgentServer.Core;
using Azure.AI.Projects;
using Factory.Core;
using Factory.Host;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry.Hosting;
using Microsoft.Extensions.AI;

// One image for all agents. The setting FACTORY_AGENT decides which one this container is.
static string? Get(string name) => Environment.GetEnvironmentVariable(name);

var settings = Settings.Read(Get);
var definition = AgentDefinition.Load(Path.Combine(settings.Files, "agents"), settings.Agent);
var own = Settings.OwnIdentity(FoundryEnvironment.IsHosted);
var project = new AIProjectClient(
    settings.Project ?? throw new InvalidOperationException("FOUNDRY_PROJECT_ENDPOINT is missing."), own);

var agent = project.AsAIAgent(
    model: settings.Model,
    name: definition.Name,
    description: definition.Description,
    instructions: AgentSetup.Instructions(definition, settings),
    tools: AgentSetup.Tools(definition, settings, Settings.DevOpsCredential(Get, own), new FoundryAgents(project)),
    clientFactory: client => client.AsBuilder().UseFunctionInvocation(configure: c =>
    {
        // A station reads, writes and tests in many small steps. The default of 40 would end it too early.
        c.MaximumIterationsPerRequest = 200;
        c.AllowConcurrentInvocation = false;
    }).Build());

var builder = AgentHost.CreateBuilder(args);
builder.Services.AddFoundryResponses(agent);
builder.RegisterProtocol("responses", endpoints => endpoints.MapFoundryResponses());
builder.Build().Run();
