using Factory.Core;
using Factory.Host;

namespace Factory.Tests;

/// <summary>The line stops between the stations, no matter what the model says.</summary>
public sealed class LineTests
{
    private sealed class Starter : IAgentStarter
    {
        public List<(string Agent, string Task)> Started { get; } = [];
        public bool Fails { get; set; }
        public Task<string> StartAsync(string agent, string task, CancellationToken stop)
        {
            if (Fails) throw new InvalidOperationException("no quota");
            Started.Add((agent, task));
            return Task.FromResult("run-1");
        }
        public Task<string> StatusAsync(string agent, string run, CancellationToken stop) => Task.FromResult("completed");
    }

    private readonly FakeDevOps devOps = new();
    private readonly Starter starter = new();
    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private LineTools Tools(int maxOpen = 3) => new(new(devOps.Client), devOps.Client, starter,
        Line.Parse(Repo.Text("line.yml")), Ownership.Parse(Repo.Text("template/factory/ownership.yml")).Agents.ToHashSet(), maxOpen);

    [Fact]
    public async Task A_wish_starts_the_requirements_engineer_with_the_next_number()
    {
        devOps.Merge("requirements-engineer", 1, id: "REQ-004");
        Assert.StartsWith("Started 'requirements-engineer' for REQ-005", await Tools().StartWish("I want to see free rooms", Stop));
        Assert.Contains("agent/requirements-engineer/REQ-005-001", devOps.Branches);
        Assert.Contains("I want to see free rooms", Assert.Single(starter.Started).Task);
    }

    [Fact]
    public async Task The_whole_line_runs_one_station_after_the_other()
    {
        await Tools().StartWish("A wish", Stop);
        var number = 1;
        foreach (var agent in Line.Parse(Repo.Text("line.yml")))
        {
            Assert.Equal(agent, starter.Started[^1].Agent);
            Assert.Equal(number, starter.Started.Count);
            // Nothing moves before the merge, neither while the agent works nor while the pull request waits.
            Assert.StartsWith("ERROR", await Tools().StartNext("REQ-001", Stop));
            var branch = Assert.Single(devOps.Branches);
            devOps.Requests.Add((number, branch, "active", false));
            Assert.Contains("waits for the review", await Tools().StartNext("REQ-001", Stop));
            devOps.Requests[^1] = (number, branch, "completed", false);
            devOps.Merge(agent, number++);
            await Tools().StartNext("REQ-001", Stop);
        }
        Assert.Equal(11, starter.Started.Count);
        Assert.Contains("passed all stations", await Tools().StartNext("REQ-001", Stop));
    }

    [Fact]
    public async Task Two_calls_at_the_same_time_start_one_agent()
    {
        devOps.Merge("requirements-engineer", 1);
        var results = await Task.WhenAll(Tools().StartNext("REQ-001", Stop), Tools().StartNext("REQ-001", Stop));
        Assert.Single(results, r => r.StartsWith("Started", StringComparison.Ordinal));
        Assert.Single(starter.Started);
    }

    [Fact]
    public async Task An_agent_that_does_not_start_leaves_no_branch()
    {
        devOps.Merge("requirements-engineer", 1);
        starter.Fails = true;
        Assert.Contains("did not start", await Tools().StartNext("REQ-001", Stop));
        Assert.Empty(devOps.Branches);
    }

    [Fact]
    public async Task A_finding_in_a_review_needs_a_person()
    {
        foreach (var (i, agent) in Line.Parse(Repo.Text("line.yml")).TakeWhile(a => a != "accessibility-specialist").Index())
            devOps.Merge(agent, i + 1, urgent: agent == "security-specialist" ? "backend-developer" : null);
        Assert.Contains("A person decides", await Tools().StartNext("REQ-001", Stop));
        Assert.Empty(starter.Started);
        Assert.StartsWith("Started 'backend-developer'", await Tools().StartStation("REQ-001", "backend-developer", "Repair F-1", Stop));
        devOps.Merge("backend-developer", 9);
        Assert.StartsWith("Started 'accessibility-specialist'", await Tools().StartNext("REQ-001", Stop));
    }

    [Fact]
    public async Task An_agent_can_split_its_work()
    {
        foreach (var (i, agent) in Line.Parse(Repo.Text("line.yml")).TakeWhile(a => a != "frontend-developer").Index())
            devOps.Merge(agent, i + 1, next: agent == "backend-developer" ? agent : "human");
        Assert.StartsWith("Started 'backend-developer'", await Tools().StartNext("REQ-001", Stop));
    }

    [Fact]
    public async Task A_requirement_can_leave_stations_out()
    {
        devOps.Merge("requirements-engineer", 1);
        devOps.Files["spec/requirements/REQ-001-rooms/requirement.md"] = "---\ntitle: x\nstations: [backend-developer]\n---\n";
        Assert.StartsWith("Started 'backend-developer'", await Tools().StartNext("REQ-001", Stop));
    }

    [Fact]
    public async Task A_closed_pull_request_starts_a_second_try()
    {
        devOps.Merge("requirements-engineer", 1);
        devOps.Branches.Add("agent/mockup-designer/REQ-001-002");
        devOps.Requests.Add((1, "agent/mockup-designer/REQ-001-002", "abandoned", false));
        await Tools().StartNext("REQ-001", Stop);
        Assert.Contains("agent/mockup-designer/REQ-001-002-r2", devOps.Branches);
    }

    [Fact]
    public async Task A_draft_asks_the_person_and_continue_starts_the_same_agent()
    {
        devOps.Merge("requirements-engineer", 1);
        devOps.Branches.Add("agent/software-architect/REQ-001-002");
        devOps.Requests.Add((7, "agent/software-architect/REQ-001-002", "active", true));
        Assert.Contains("needs an answer", await Tools().LineStatus("REQ-001", Stop));
        Assert.StartsWith("Started 'software-architect'", await Tools().ContinueStation("REQ-001", Stop));
        Assert.Contains("read_feedback", Assert.Single(starter.Started).Task);
    }

    [Fact]
    public async Task Too_much_open_work_stops_the_line()
    {
        devOps.Merge("requirements-engineer", 1);
        devOps.Merge("requirements-engineer", 1, id: "REQ-002");
        devOps.Branches.Add("agent/mockup-designer/REQ-002-002");
        Assert.Contains("the limit is 1", await Tools(maxOpen: 1).StartNext("REQ-001", Stop));
    }

    [Theory]
    [InlineData("REQ-1")]
    [InlineData("../x")]
    [InlineData("REQ-999")]
    public async Task Unknown_requirements_are_refused(string id) => Assert.StartsWith("ERROR", await Tools().StartNext(id, Stop));

    [Fact]
    public async Task Only_agents_of_the_factory_can_be_started()
    {
        devOps.Merge("requirements-engineer", 1);
        Assert.StartsWith("ERROR", await Tools().StartStation("REQ-001", "line-manager", "x", Stop));
        Assert.StartsWith("ERROR", await Tools().RunStatus("somebody", "x", Stop));
    }
}
