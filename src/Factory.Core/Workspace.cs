namespace Factory.Core;

public sealed record WorkspaceOptions(string Folder, string GitUrl, string Python, string ToolHome);

/// <summary>
/// The clone of the product repository in the sandbox of one chat. All file access of an agent goes
/// through here, so paths cannot leave the clone and writes respect the folders of the agent.
/// </summary>
public sealed class Workspace(
    WorkspaceOptions options, string agent, Func<CancellationToken, Task<string?>> gitToken)
{
    private const int MaxFileBytes = 1_000_000;
    private const string RecordFile = "factory-task";
    private string Root => Path.Combine(options.Folder, "product");
    private string Trusted => Path.Combine(options.Folder, "main");
    private string StateFile => Path.Combine(options.Folder, RecordFile);

    public AgentBranch? Branch => File.Exists(StateFile) ? AgentBranch.Parse(File.ReadAllText(StateFile).Trim()) : null;

    private AgentBranch Current => Branch ?? throw new FactoryException("There is no task yet. Call start_task first.");

    /// <summary>A safe environment for everything that runs in the clone. No variable of the host is passed on.</summary>
    private Dictionary<string, string> Environment => new()
    {
        ["PATH"] = System.Environment.GetEnvironmentVariable("PATH") ?? "/usr/local/bin:/usr/bin:/bin",
        ["HOME"] = options.ToolHome,
        ["LANG"] = "C.UTF-8",
        ["CI"] = "true",
        ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
        ["DOTNET_NOLOGO"] = "1",
        ["PLAYWRIGHT_BROWSERS_PATH"] = System.Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH") ?? "",
        ["GIT_TERMINAL_PROMPT"] = "0",
    };

    public async Task<string> OpenAsync(AgentBranch branch, CancellationToken stop)
    {
        Directory.CreateDirectory(options.Folder);
        Directory.CreateDirectory(options.ToolHome);
        if (!Directory.Exists(Path.Combine(Root, ".git")))
            await GitAsync(options.Folder, true, stop, "clone", "--no-checkout", options.GitUrl, Root);
        else if (Branch is { } before && before != branch && await IsDirtyAsync(stop))
            throw new FactoryException($"There are changes for {before.Name} that are not in a pull request. Finish that task first, or start a new chat.");

        await GitAsync(Root, true, stop, "fetch", "--prune", "--tags", "origin");
        var exists = (await TryGitAsync(Root, stop, "rev-parse", "--verify", "--quiet", $"refs/remotes/origin/{branch.Name}")).Ok;
        if (Branch != branch || !(await IsDirtyAsync(stop)))
            await GitAsync(Root, false, stop, "checkout", "--force", "-B", branch.Name, exists ? $"origin/{branch.Name}" : "origin/main");
        await File.WriteAllTextAsync(StateFile, branch.Name, stop);

        // The rules come from main, never from the branch of the agent.
        if (Directory.Exists(Trusted)) await GitAsync(Root, false, stop, "worktree", "remove", "--force", Trusted);
        await GitAsync(Root, false, stop, "worktree", "add", "--detach", "--force", Trusted, "origin/main");
        return exists ? "continued" : "new";
    }

    public async Task<bool> IsDirtyAsync(CancellationToken stop) =>
        (await GitAsync(Root, false, stop, "status", "--porcelain")).Trim().Length > 0;

    // Files ----------------------------------------------------------------------------------

    public string Rules => File.ReadAllText(Path.Combine(Trusted, "AGENTS.md"));
    public Ownership Ownership => Ownership.Parse(File.ReadAllText(Path.Combine(Trusted, "factory/ownership.yml")));

    /// <summary>The folder of the requirement, or null if it does not exist yet.</summary>
    public string? RequirementFolder(string id)
    {
        var parent = Path.Combine(Root, "spec/requirements");
        return Directory.Exists(parent)
            ? Directory.GetDirectories(parent, $"{id}-*").Select(d => Path.GetRelativePath(Root, d)).Order().FirstOrDefault()
            : null;
    }

    /// <summary>Where the work record of this task belongs. Null until a new requirement has a folder.</summary>
    public string? RecordPath()
    {
        var folder = Current.Scope == "task" ? "factory" : RequirementFolder(Current.Scope);
        return folder is null ? null : $"{folder}/records/{Current.Number:000}-{agent}.yml";
    }

    public async Task<IReadOnlyList<string>> FilesAsync(string pattern, CancellationToken stop)
    {
        _ = Current;
        var listed = await GitAsync(Root, false, stop, "ls-files", "-z", "--cached", "--others", "--exclude-standard");
        return [.. listed.Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct()
            .Where(f => File.Exists(Path.Combine(Root, f)) && (pattern.Length == 0 || Ownership.Matches(f, [pattern])))
            .Order(StringComparer.Ordinal)];
    }

    public async Task<string> ReadAsync(string path, CancellationToken stop)
    {
        var full = Resolve(path);
        if (!File.Exists(full)) throw new FactoryException($"{path} does not exist.");
        if (new FileInfo(full).Length > MaxFileBytes) throw new FactoryException($"{path} is larger than 1 MB.");
        var text = await File.ReadAllTextAsync(full, stop);
        return text.Contains('\0') ? throw new FactoryException($"{path} is not a text file.") : text;
    }

    public async Task WriteAsync(string path, string content, CancellationToken stop)
    {
        var full = Resolve(path);
        Allow(path);
        var old = File.Exists(full) ? await File.ReadAllTextAsync(full, stop) : null;
        if (OnlyPending(path) && (old is null || !SameWithoutPending(old, content)))
            throw new FactoryException($"{path}: you may only remove the tag @pending here. Propose the requirements engineer.");
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllTextAsync(full, content, stop);
    }

    public async Task ReplaceAsync(string path, string oldText, string newText, CancellationToken stop)
    {
        var text = await ReadAsync(path, stop);
        var first = oldText.Length == 0 ? -1 : text.IndexOf(oldText, StringComparison.Ordinal);
        if (first < 0) throw new FactoryException($"{path} does not contain this text. Read the file again.");
        if (text.IndexOf(oldText, first + 1, StringComparison.Ordinal) >= 0)
            throw new FactoryException($"{path} contains this text more than once. Add more of its surroundings.");
        await WriteAsync(path, text[..first] + newText + text[(first + oldText.Length)..], stop);
    }

    public void Delete(string path)
    {
        var full = Resolve(path);
        Allow(path);
        if (OnlyPending(path)) throw new FactoryException($"{path}: you may not delete an approved user test.");
        if (!File.Exists(full)) throw new FactoryException($"{path} does not exist.");
        File.Delete(full);
    }

    private bool OnlyPending(string path) => !Ownership.MayWrite(agent, path, RecordPath() ?? "")
        ? false
        : Ownership.MayOnlyRemovePending(agent, path);

    private void Allow(string path)
    {
        if (!Ownership.MayWrite(agent, path, RecordPath() ?? ""))
            throw new FactoryException(
                $"'{agent}' must not change {path}. Your folders: {Ownership.Describe(agent)}. " +
                "Propose the right agent in your work record instead.");
    }

    private static bool SameWithoutPending(string a, string b)
    {
        static IEnumerable<string> Clean(string text) => text.ReplaceLineEndings("\n").Split('\n')
            .Select(l => l.TrimStart().StartsWith('@')
                ? string.Join(' ', l.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t != "@pending"))
                : l.TrimEnd())
            .Where(l => l.Length > 0);
        return Clean(a).SequenceEqual(Clean(b));
    }

    /// <summary>Turns a path into a full one and rejects everything that leaves the clone, also through a link.</summary>
    public string Resolve(string path)
    {
        _ = Current;
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Contains('\\') || path.Contains('\0'))
            throw new FactoryException("Use a path relative to the repository, such as spec/glossary.md.");
        var parts = path.Split('/');
        if (parts.Any(p => p is "" or "." or "..") || parts[0].Equals(".git", StringComparison.OrdinalIgnoreCase))
            throw new FactoryException($"The path {path} is not allowed.");
        var current = Root;
        foreach (var part in parts)
        {
            current = Path.Combine(current, part);
            if (new FileInfo(current).LinkTarget is not null)
                throw new FactoryException($"{path} leads through a link, which is not allowed.");
        }
        return current;
    }

    // Commands -------------------------------------------------------------------------------

    public Task<ShellResult> CommandAsync(string command, TimeSpan timeout, CancellationToken stop)
    {
        _ = Current;
        return Shell.RunAsync("/bin/bash", ["-c", command], Root, Environment, timeout, stop);
    }

    public Task<ShellResult> StatusAsync(CancellationToken stop)
    {
        _ = Current;
        return Shell.RunAsync(options.Python, [Path.Combine(Trusted, "factory/scripts/status.py")],
            Root, Environment, TimeSpan.FromMinutes(2), stop);
    }

    // Finish ---------------------------------------------------------------------------------

    /// <summary>Commits and checks the work. Returns the problems, or an empty list if it was pushed.</summary>
    public async Task<IReadOnlyList<string>> SubmitAsync(string title, bool runGates, CancellationToken stop)
    {
        var branch = Current;
        var head = (await GitAsync(Root, false, stop, "rev-parse", "--abbrev-ref", "HEAD")).Trim();
        if (head != branch.Name) return [$"The clone is on the branch {head}, not on {branch.Name}. Do not change branches by hand."];

        await GitAsync(Root, false, stop, "add", "--all");
        if (await IsDirtyAsync(stop))
            await GitAsync(Root, false, stop,
                "-c", $"user.name={agent}", "-c", $"user.email={agent}@agents.invalid", "commit", "--no-verify", "-m", title);

        // What matters is the difference to main, no matter how it got there.
        var changed = (await GitAsync(Root, false, stop, "diff", "--name-only", "--no-renames", "-z", "origin/main...HEAD"))
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);
        if (changed.Length == 0) return ["Nothing has changed."];
        var record = RecordPath();
        var problems = changed.Where(f => !Ownership.MayWrite(agent, f, record ?? ""))
            .Select(f => $"{f}: '{agent}' must not change this file. Restore it with git checkout origin/main -- {f}").ToList();
        if (record is null || !changed.Contains(record))
            problems.Add($"The work record {record ?? $"in the folder of {branch.Scope}"} is missing. See the skill work-record.");
        if (problems.Count > 0) return problems;

        if (runGates)
        {
            var gates = await Shell.RunAsync(options.Python,
                [Path.Combine(Trusted, "factory/scripts/gates.py"), "all", "--base", "origin/main", "--author", agent],
                Root, Environment, TimeSpan.FromMinutes(5), stop);
            if (!gates.Ok) return [$"The gates found problems:\n{AzureDevOps.End(gates.Output, 8000)}"];
        }
        await GitAsync(Root, true, stop, "push", "origin", $"HEAD:refs/heads/{branch.Name}");
        return [];
    }

    // Git ------------------------------------------------------------------------------------

    private async Task<string> GitAsync(string folder, bool remote, CancellationToken stop, params string[] arguments)
    {
        var result = await RunGitAsync(folder, remote, stop, arguments);
        return result.Ok
            ? result.Result
            : throw new FactoryException($"git {arguments.First(a => !a.StartsWith('-'))} failed: {AzureDevOps.End(result.Output.Trim(), 1500)}");
    }

    private Task<ShellResult> TryGitAsync(string folder, CancellationToken stop, params string[] arguments) =>
        RunGitAsync(folder, false, stop, arguments);

    private async Task<ShellResult> RunGitAsync(string folder, bool remote, CancellationToken stop, string[] arguments)
    {
        var environment = Environment;
        // Configuration in variables is not visible in the process list and not stored in the clone.
        // Hooks and the file monitor are switched off, because commands of the agent can write into .git.
        var settings = new List<(string, string)> { ("core.hooksPath", "/dev/null"), ("core.fsmonitor", "false") };
        if (remote && await gitToken(stop) is { } token)
            settings.Add(($"http.{options.GitUrl}.extraheader", $"AUTHORIZATION: bearer {token}"));
        environment["GIT_CONFIG_COUNT"] = settings.Count.ToString();
        foreach (var (i, (key, value)) in settings.Index())
            (environment[$"GIT_CONFIG_KEY_{i}"], environment[$"GIT_CONFIG_VALUE_{i}"]) = (key, value);
        return await Shell.RunAsync("git", arguments, folder, environment, TimeSpan.FromMinutes(10), stop);
    }
}
