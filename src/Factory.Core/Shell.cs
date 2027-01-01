using System.Diagnostics;
using System.Text;

namespace Factory.Core;

/// <param name="Output">Everything that was printed, for people and agents.</param>
/// <param name="Result">Only the standard output without the last line break, for programs.</param>
public sealed record ShellResult(int ExitCode, string Output, string Result)
{
    public bool Ok => ExitCode == 0;
}

public static class Shell
{
    /// <summary>
    /// Runs a program with exactly the environment that is passed. Nothing is inherited, because the
    /// variables of the host lead to the sign-in of the agent.
    /// </summary>
    public static async Task<ShellResult> RunAsync(
        string program, IEnumerable<string> arguments, string folder, IReadOnlyDictionary<string, string> environment,
        TimeSpan timeout, CancellationToken stop = default)
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = folder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        start.Environment.Clear();
        foreach (var (key, value) in environment) start.Environment[key] = value;

        using var process = new Process { StartInfo = start };
        var output = new StringBuilder();
        var result = new List<string>();
        void Add(string? line) { if (line is not null) lock (output) output.AppendLine(line); }
        process.OutputDataReceived += (_, e) => { Add(e.Data); if (e.Data is not null) lock (output) result.Add(e.Data); };
        process.ErrorDataReceived += (_, e) => Add(e.Data);
        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            stop.ThrowIfCancellationRequested();
            Add($"Stopped after {timeout.TotalMinutes:0} minutes.");
            lock (output) return new(-1, output.ToString(), string.Join('\n', result));
        }
        lock (output) return new(process.ExitCode, output.ToString(), string.Join('\n', result));
    }
}
