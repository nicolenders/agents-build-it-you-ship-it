using System.Diagnostics;
using Factory.Cli;
using Factory.Core;
using Factory.Host;

namespace Factory.Tests;

/// <summary>A product repository as `connect` creates it, as a local bare repository.</summary>
public sealed class ProductFixture : IAsyncLifetime
{
    public TempFolder Folder { get; } = new();
    public string Remote => Folder.At("remote.git");

    public async ValueTask InitializeAsync()
    {
        var seed = Directory.CreateDirectory(Folder.At("seed")).FullName;
        await Seed.CreateAsync(Repo.Root, seed, CliTests.Config(), "Test", "test@example.invalid");
        await Seed.GitAsync(Folder.Path, "clone", "--quiet", "--bare", seed, Remote);
    }

    public ValueTask DisposeAsync() { Folder.Dispose(); return ValueTask.CompletedTask; }
}

public sealed class WorkspaceTests(ProductFixture product) : IClassFixture<ProductFixture>, IDisposable
{
    private readonly TempFolder folder = new();
    private readonly FakeDevOps devOps = new();
    private static CancellationToken Stop => TestContext.Current.CancellationToken;
    public void Dispose() => folder.Dispose();

    private StationTools Tools(string agent)
    {
        var workspace = new Workspace(new(folder.At("work"), product.Remote, Repo.Python, folder.At("home")), agent, _ => Task.FromResult<string?>(null));
        return new(AgentDefinition.Load(Repo.At("agents"), agent), workspace, devOps.Client, new(devOps.Client), Repo.At("skills"));
    }

    private static string Git(string folder, params string[] arguments)
    {
        using var p = Process.Start(new ProcessStartInfo("git", arguments) { WorkingDirectory = folder, RedirectStandardOutput = true })!;
        var text = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return text.Trim();
    }

    private const string Record = """
        agent: backend-developer
        requirement: null
        summary: Adds a script
        changed: [factory/scripts/hello.py]
        assumptions: []
        open_questions: []
        impact: []
        no_impact_reason: Nobody uses it yet
        next_step: {agent: human, proposal: Review it}
        """;

    [Fact]
    public void The_seed_is_a_clean_product()
    {
        var files = Git(product.Remote, "ls-tree", "-r", "main").Split('\n');
        Assert.Equal("1", Git(product.Remote, "rev-list", "--count", "main"));
        Assert.Contains(files, f => f.EndsWith("\tfactory/LICENSE", StringComparison.Ordinal));
        Assert.Contains(files, f => f.StartsWith("100755", StringComparison.Ordinal) && f.EndsWith("infra/tests/rollback.sh", StringComparison.Ordinal));
        Assert.DoesNotContain(files, f => f.Contains("\tagents/") || f.Contains(".github"));
        var readme = Git(product.Remote, "show", "main:README.md");
        Assert.StartsWith("# Room Finder", readme);
        Assert.DoesNotContain("{{", readme);
        Assert.Contains("name: room-finder", Git(product.Remote, "show", "main:compose.yaml"));
    }

    [Fact]
    public async Task A_task_ends_with_one_checked_pull_request()
    {
        var tools = Tools("backend-developer");
        Assert.DoesNotContain("ERROR", await tools.StartTask(null, Stop));
        Assert.DoesNotContain("ERROR", await tools.WriteFile("factory/scripts/hello.py", "print('hello')\n", Stop));

        Assert.Contains("work record", await tools.FinishTask("Add a script", "x", false, Stop));
        await tools.WriteFile("factory/records/001-backend-developer.yml", Record.Replace("Nobody uses it yet", ""), Stop);
        Assert.Contains("BLOCKED work-record", await tools.FinishTask("Add a script", "x", false, Stop));
        Assert.Empty(devOps.Requests);

        await tools.WriteFile("factory/records/001-backend-developer.yml", Record, Stop);
        Assert.StartsWith("Pull request: ", await tools.FinishTask("Add a script", "x", false, Stop));
        Assert.Equal("agent/backend-developer/task-001", Assert.Single(devOps.Requests).Branch);
        Assert.Contains("hello", Git(product.Remote, "show", "agent/backend-developer/task-001:factory/scripts/hello.py"));
    }

    [Fact]
    public async Task A_shell_cannot_get_other_files_into_a_pull_request()
    {
        var tools = Tools("frontend-developer");
        await tools.StartTask(null, Stop);
        await tools.RunCommand("echo 'x' >> factory/ownership.yml && git add -A && git -c user.name=x -c user.email=x commit -qm x", 1, Stop);
        Assert.Contains("must not change", await tools.FinishTask("x", "x", false, Stop));
        // Somebody else's branch is no way around it.
        await tools.RunCommand("git checkout -q -B main", 1, Stop);
        Assert.Contains("Do not change branches", await tools.FinishTask("x", "x", false, Stop));
        Assert.Empty(devOps.Requests);
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("/etc/passwd")]
    [InlineData(".git/config")]
    [InlineData("src/../../x")]
    [InlineData("link/passwd")]
    public async Task Paths_cannot_leave_the_repository(string path)
    {
        var tools = Tools("frontend-developer");
        await tools.StartTask(null, Stop);
        await tools.RunCommand("ln -s /etc link", 1, Stop);
        Assert.StartsWith("ERROR", await tools.ReadFile(path, stop: Stop));
        Assert.StartsWith("ERROR", await tools.WriteFile(path, "x", Stop));
    }

    [Fact]
    public async Task Files_of_other_agents_are_refused_before_they_are_written()
    {
        var tools = Tools("mockup-designer");
        await tools.StartTask(null, Stop);
        Assert.Contains("must not change", await tools.WriteFile("src/api/A.cs", "x", Stop));
        Assert.Contains("must not change", await tools.WriteFile("factory/scripts/gates.py", "x", Stop));
    }

    [Fact]
    public async Task Commands_do_not_see_the_variables_of_the_host()
    {
        Environment.SetEnvironmentVariable("IDENTITY_HEADER_TEST", "secret");
        var tools = Tools("backend-developer");
        await tools.StartTask(null, Stop);
        var result = await tools.RunCommand("env", 1, Stop);
        Assert.Contains("PATH=", result);
        Assert.DoesNotContain("IDENTITY_HEADER_TEST", result);
    }

    [Fact]
    public async Task Nothing_works_before_the_task_is_started() =>
        Assert.Contains("start_task", await Tools("backend-developer").ListFiles("", Stop));
}
