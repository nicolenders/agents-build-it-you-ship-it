using System.Text.RegularExpressions;
using Factory.Cli;
using Factory.Core;
using Factory.Host;

namespace Factory.Tests;

/// <summary>The text files of the factory fit together.</summary>
public sealed partial class DefinitionTests
{
    private static readonly IReadOnlyList<AgentDefinition> All = AgentDefinition.LoadAll(Repo.At("agents"));
    private static readonly Ownership Rules = Ownership.Parse(Repo.Text("template/factory/ownership.yml"));
    public static TheoryData<string> Names => [.. All.Select(a => a.Name)];

    private static IList<string> Tools(AgentDefinition agent)
    {
        using var files = Files();
        var settings = new Settings(agent.Name, "m", FakeDevOps.Target, files.Path, files.At("work"), "python3", null);
        return [.. AgentSetup.Tools(agent, settings, new Azure.Identity.AzureCliCredential(), null!).Select(t => t.Name)];
    }

    /// <summary>The same layout as /app/factory in the image.</summary>
    public static TempFolder Files()
    {
        var folder = new TempFolder();
        Directory.CreateDirectory(folder.At("skills"));
        foreach (var skill in Directory.GetDirectories(Repo.At("skills"))) Directory.CreateDirectory(Path.Combine(folder.At("skills"), Path.GetFileName(skill)));
        File.Copy(Repo.At("line.yml"), folder.At("line.yml"));
        File.Copy(Repo.At("template/factory/ownership.yml"), folder.At("ownership.yml"));
        return folder;
    }

    [Fact]
    public void There_are_twelve_agents_and_a_line_manager()
    {
        Assert.Equal(13, All.Count);
        Assert.Equal(All.Select(a => a.Name).Where(n => n != Core.Names.LineManager).Order(), Rules.Agents.Order());
    }

    [Fact]
    public void The_line_names_every_agent_except_the_project_lead()
    {
        var line = Line.Parse(Repo.Text("line.yml"));
        Assert.Equal(Line.First, line[0]);
        Assert.Equal(Rules.Agents.Where(a => a != "project-lead").Order(), line.Order());
    }

    [Theory, MemberData(nameof(Names))]
    public void An_agent_file_is_complete(string name)
    {
        var agent = All.Single(a => a.Name == name);
        Assert.True(File.Exists(Repo.At($"agents/{name}.agent.md")));
        Assert.InRange(agent.Prompt.Length, 500, 30_000);
        Assert.True(agent.Description.Length <= 512, "Foundry shortens the description.");
        Assert.All(agent.Next, n => Assert.Contains(All, a => a.Name == n.Agent));
        // The line manager starts others, and nobody else can.
        Assert.Equal(name == Core.Names.LineManager, agent.Has("line"));
        if (agent.Has("line")) Assert.Equal(["line"], agent.Tools);
    }

    [Theory, MemberData(nameof(Names))]
    public void Every_tool_in_a_prompt_exists_for_this_agent(string name)
    {
        var agent = All.Single(a => a.Name == name);
        var known = All.SelectMany(Tools).ToHashSet();
        var mine = Tools(agent);
        Assert.All(Code().Matches(agent.Prompt).Select(m => m.Groups[1].Value).Where(known.Contains), t => Assert.Contains(t, mine));
    }

    [Theory, MemberData(nameof(Names))]
    public void No_agent_has_a_tool_to_approve_or_merge(string name) =>
        Assert.DoesNotContain(Tools(All.Single(a => a.Name == name)), t => t.Contains("merge") || t.Contains("approve") || t.Contains("vote"));

    [Fact]
    public void Every_agent_has_example_tasks() =>
        Assert.Equal(All.Select(a => a.Name).Order(), Directory.GetFiles(Repo.At("evals"), "*.yml").Select(Path.GetFileNameWithoutExtension).Order());

    [Theory]
    [InlineData("backend-developer", "src/api/A.cs", true)]
    [InlineData("backend-developer", "src/web/a.ts", false)]
    [InlineData("backend-developer", "factory/ownership.yml", false)]
    [InlineData("devops-engineer", "pipelines/pull-request.yml", true)]
    [InlineData("frontend-developer", "pipelines/pull-request.yml", false)]
    [InlineData("requirements-engineer", "spec/requirements/REQ-001-x/requirement.md", true)]
    [InlineData("software-architect", "AGENTS.md", false)]
    public void Ownership_is_the_one_of_the_gates(string agent, string path, bool allowed) =>
        Assert.Equal(allowed, Rules.MayWrite(agent, path, "record"));

    [Theory]
    [InlineData("a/**", "a/b/c.md", true)]
    [InlineData("a/**", "a", false)]
    [InlineData("**/x.md", "x.md", true)]
    [InlineData("a/*/c", "a/b/c", true)]
    [InlineData("a/*/c", "a/b/b/c", false)]
    [InlineData("a.md", "aXmd", false)]
    public void Patterns_mean_the_same_as_in_python(string pattern, string path, bool match) =>
        Assert.Equal(match, Ownership.Matches(path, [pattern]));

    [Theory]
    [InlineData("agent/backend-developer/REQ-007-003", true)]
    [InlineData("refs/heads/agent/backend-developer/task-003-r2", true)]
    [InlineData("agent/backend-developer/REQ-007", false)]
    [InlineData("main", false)]
    public void Branches_are_recognised(string name, bool valid) => Assert.Equal(valid, AgentBranch.Parse(name) is not null);

    [Fact]
    public void An_unknown_tool_is_an_error() =>
        Assert.Throws<FormatException>(() => AgentDefinition.Parse("---\nname: abc\ndescription: x\ntools: [merge]\n---\nx"));

    [Fact]
    public void The_images_contain_the_browser_that_the_user_tests_need()
    {
        var version = Regex.Match(Repo.Text("template/src/e2e/package.json"), "\"@playwright/test\": \"([^\"]+)\"").Groups[1].Value;
        Assert.Contains($"playwright:v{version}-noble", Repo.Text("Dockerfile"));
    }

    [GeneratedRegex("`([a-z_]+)`")]
    private static partial Regex Code();
}
