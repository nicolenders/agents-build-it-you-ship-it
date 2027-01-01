using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Factory.Core;

namespace Factory.Cli;

/// <summary>Turns the folder template/ into the first commit of the product repository.</summary>
public static partial class Seed
{
    /// <summary>Part of Azure resource names: 2 to 20 lowercase letters, numbers and single hyphens.</summary>
    public static string ShortName(string name)
    {
        var plain = name.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        plain = Other().Replace(plain, "-").TrimStart('-', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        plain = (plain.Length > 20 ? plain[..20] : plain).Trim('-');
        return plain.Length >= 2 ? plain : "product";
    }

    /// <summary>
    /// Creates a repository with one commit. The files come from Git and not from the disk, so that
    /// scripts stay executable on Windows and local files never get in.
    /// </summary>
    public static async Task CreateAsync(
        string root, string target, FactoryConfig config, string author, string email)
    {
        await GitAsync(target, "init", "--quiet", "--initial-branch", "main");
        await GitAsync(target, "fetch", "--quiet", "--depth", "1", new Uri(Path.GetFullPath(root)).AbsoluteUri, "HEAD");
        await GitAsync(target, "read-tree", "FETCH_HEAD:template");
        await GitAsync(target, "checkout-index", "--all");

        var shortName = ShortName(config.ProductName);
        Replace(target, "README.md", ("{{name}}", config.ProductName), ("{{url}}", config.DevOps.GitUrl));
        Replace(target, "compose.yaml", ("\nname: product\n", $"\nname: {shortName}\n"));
        Replace(target, "infra/main.bicepparam", ("applicationName = 'product'", $"applicationName = '{shortName}'"));
        File.Copy(Path.Combine(root, "LICENSE"), Path.Combine(target, "factory/LICENSE"));

        await GitAsync(target, "add", "--all");
        await GitAsync(target, "-c", $"user.name={author}", "-c", $"user.email={email}", "-c", "commit.gpgsign=false",
            "commit", "--quiet", "--no-verify", "-m", "Start from the software factory");
    }

    /// <summary>Git writes its objects read-only, and Windows refuses to delete such files. Only .git is touched, which has no links.</summary>
    public static void Delete(string folder)
    {
        if (OperatingSystem.IsWindows())
            foreach (var file in Directory.EnumerateFiles(Path.Combine(folder, ".git"), "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(folder, recursive: true);
    }

    private static void Replace(string target, string path, params (string Old, string New)[] values)
    {
        var file = Path.Combine(target, path);
        var text = File.ReadAllText(file);
        foreach (var (old, @new) in values)
            text = text.Contains(old, StringComparison.Ordinal)
                ? text.Replace(old, @new)
                : throw new FactoryException($"template/{path} does not contain '{old.Trim()}'.");
        File.WriteAllText(file, text, new UTF8Encoding(false));
    }

    public static Task GitAsync(string folder, params string[] arguments) => GitWithTokenAsync(folder, null, arguments);

    /// <summary>The token goes through a variable, so that it is not visible in the list of processes.</summary>
    public static async Task GitWithTokenAsync(string folder, string? token, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardError = true, RedirectStandardOutput = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        if (token is not null)
        {
            start.Environment["GIT_CONFIG_COUNT"] = "2";
            start.Environment["GIT_CONFIG_KEY_0"] = "http.extraheader";
            start.Environment["GIT_CONFIG_VALUE_0"] = $"AUTHORIZATION: bearer {token}";
            start.Environment["GIT_CONFIG_KEY_1"] = "credential.helper";
            start.Environment["GIT_CONFIG_VALUE_1"] = "";
        }
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await output;
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new FactoryException($"git {arguments.First(a => !a.StartsWith('-') && !a.Contains('='))} failed: {error.Trim()}");
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex Other();
}
