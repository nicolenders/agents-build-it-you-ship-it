using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Factory.Core;

namespace Factory.Cli;

/// <summary>Questions and answers. Tests pass their own reader and writer.</summary>
public sealed class Terminal(TextReader input, TextWriter output)
{
    public void Say(string text = "") => output.WriteLine(text);

    public string Ask(string question, string? proposal = null, Regex? valid = null, string? hint = null)
    {
        while (true)
        {
            output.Write(proposal is null ? $"{question}: " : $"{question} [{proposal}]: ");
            var line = (input.ReadLine() ?? throw new FactoryException("There is no more input.")).Trim();
            var answer = line.Length > 0 ? line : proposal ?? "";
            if (answer.Length > 0 && (valid is null || valid.IsMatch(answer))) return answer;
            Say(hint ?? "This value is not valid.");
        }
    }

    public bool Confirm(string question, bool proposal)
    {
        while (true)
        {
            output.Write($"{question} [{(proposal ? "Y/n" : "y/N")}]: ");
            switch ((input.ReadLine() ?? throw new FactoryException("There is no more input.")).Trim().ToLowerInvariant())
            {
                case "": return proposal;
                case "y" or "yes" or "j" or "ja": return true;
                case "n" or "no" or "nein": return false;
            }
        }
    }

    public int Choose(string question, IReadOnlyList<string> options)
    {
        for (var i = 0; i < options.Count; i++) Say($"  {i + 1}  {options[i]}");
        while (true)
            if (int.TryParse(Ask(question, "1"), out var n) && n >= 1 && n <= options.Count) return n - 1;
    }
}

/// <summary>Calls the Azure CLI with the sign-in of the person.</summary>
public interface IAzure
{
    Task<string> RunAsync(params string[] arguments);
    /// <summary>For long commands: the person sees the output directly.</summary>
    Task ShowAsync(params string[] arguments);
}

public static class AzureExtensions
{
    public static async Task<JsonNode?> JsonAsync(this IAzure az, params string[] arguments)
    {
        var text = await az.RunAsync([.. arguments, "--output", "json"]);
        return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
    }

    public static async Task<JsonNode?> TryJsonAsync(this IAzure az, params string[] arguments)
    {
        try { return await az.JsonAsync(arguments); }
        catch (FactoryException e) when (e.Message.Contains("NotFound", StringComparison.OrdinalIgnoreCase)
            || e.Message.Contains("could not be found", StringComparison.OrdinalIgnoreCase)) { return null; }
    }
}

public sealed class AzureCli : IAzure
{
    public async Task<string> RunAsync(params string[] arguments)
    {
        using var process = Start(arguments, redirect: true);
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode == 0
            ? await output
            : throw new FactoryException($"az {string.Join(' ', arguments.Take(4))} failed: {(await error).Trim()}");
    }

    public async Task ShowAsync(params string[] arguments)
    {
        using var process = Start(arguments, redirect: false);
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new FactoryException($"az {string.Join(' ', arguments.Take(4))} failed, see above.");
    }

    private static Process Start(string[] arguments, bool redirect)
    {
        // On Windows, az is a batch file, and only cmd can start one. Values were checked before, see Valid.
        var windows = OperatingSystem.IsWindows();
        var start = new ProcessStartInfo(windows ? "cmd.exe" : "az") { RedirectStandardOutput = redirect, RedirectStandardError = redirect };
        if (windows) { start.ArgumentList.Add("/c"); start.ArgumentList.Add("az"); }
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        try { return Process.Start(start)!; }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new FactoryException("The Azure CLI is missing. Install it: https://learn.microsoft.com/cli/azure/install-azure-cli");
        }
    }
}
