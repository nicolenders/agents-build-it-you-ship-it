using System.Text.RegularExpressions;

namespace Factory.Core;

/// <summary>
/// The same rules as the gate "ownership", checked before a file is written. The gate in the
/// pipeline stays the decision, because a shell command can write without asking this class.
/// </summary>
public sealed class Ownership
{
    private readonly Rules rules;

    private Ownership(Rules rules) => this.rules = rules;

    public static Ownership Parse(string yaml) => new(Yaml.Read<Rules>(yaml));

    public IReadOnlyCollection<string> Agents => rules.Agents.Keys;

    public bool MayWrite(string agent, string path, string recordPath) =>
        path == recordPath
        || Matches(path, rules.Shared)
        || Matches(path, rules.Agents.GetValueOrDefault(agent) ?? [])
        || MayOnlyRemovePending(agent, path);

    public bool MayOnlyRemovePending(string agent, string path) =>
        Matches(path, rules.PendingTagOnly.GetValueOrDefault(agent) ?? []);

    public string Describe(string agent) =>
        string.Join(", ", (rules.Agents.GetValueOrDefault(agent) ?? []).Concat(rules.Shared));

    public static bool Matches(string path, IEnumerable<string> patterns) => patterns.Any(p => Glob(p).IsMatch(path));

    /// <summary>** crosses folders, * does not. Same meaning as full_match in Python.</summary>
    private static Regex Glob(string pattern)
    {
        var parts = pattern.Split('/');
        var regex = string.Concat(parts.Select((part, i) =>
        {
            var last = i == parts.Length - 1;
            if (part == "**") return last ? "(?:[^/]+/)*[^/]*" : "(?:[^/]+/)*";
            return Regex.Escape(part).Replace(@"\*", "[^/]*") + (last ? "" : "/");
        }));
        return new($@"\A{regex}\z", RegexOptions.CultureInvariant);
    }

    private sealed class Rules
    {
        public List<string> Shared { get; set; } = [];
        public Dictionary<string, List<string>> Agents { get; set; } = [];
        public Dictionary<string, List<string>> PendingTagOnly { get; set; } = [];
    }
}
