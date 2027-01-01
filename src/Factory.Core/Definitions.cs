using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Factory.Core;

public sealed record NextStep(string Agent, string When);

/// <summary>One agent file: a little YAML at the top, then the prompt.</summary>
public sealed partial record AgentDefinition(
    string Name, string Description, IReadOnlyList<string> Tools, IReadOnlyList<NextStep> Next, string Prompt)
{
    public static readonly IReadOnlySet<string> KnownTools =
        new HashSet<string> { "read", "edit", "execute", "work-items", "line" };

    public bool Has(string tool) => Tools.Contains(tool);

    public static AgentDefinition Parse(string text)
    {
        var (meta, body) = Yaml.Frontmatter<Meta>(text);
        if (string.IsNullOrWhiteSpace(meta.Name) || string.IsNullOrWhiteSpace(meta.Description))
            throw new FormatException("An agent file needs 'name' and 'description'.");
        if (meta.Tools.Except(KnownTools).ToList() is { Count: > 0 } unknown)
            throw new FormatException($"{meta.Name}: unknown tools {string.Join(", ", unknown)}.");
        return new(meta.Name, meta.Description, meta.Tools,
            [.. meta.Next.Select(n => new NextStep(n.Agent, n.When))], body.Trim());
    }

    public static AgentDefinition Load(string folder, string name) =>
        Names.IsAgent(name)
            ? Parse(File.ReadAllText(Path.Combine(folder, $"{name}.agent.md")))
            : throw new ArgumentException($"'{name}' is not a name of an agent.");

    public static IReadOnlyList<AgentDefinition> LoadAll(string folder) =>
        [.. Directory.GetFiles(folder, "*.agent.md").Order(StringComparer.Ordinal).Select(f => Parse(File.ReadAllText(f)))];

    private sealed class Meta
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public List<string> Tools { get; set; } = [];
        public List<Step> Next { get; set; } = [];
    }

    private sealed class Step
    {
        public string Agent { get; set; } = "";
        public string When { get; set; } = "";
    }
}

public static partial class Names
{
    public const string LineManager = "line-manager";

    public static bool IsAgent(string? name) => name is not null && AgentName().IsMatch(name);
    public static bool IsRequirement(string? id) => id is not null && RequirementId().IsMatch(id);

    [GeneratedRegex(@"\A[a-z][a-z-]{1,40}[a-z]\z")]
    private static partial Regex AgentName();

    [GeneratedRegex(@"\AREQ-[0-9]{3}\z")]
    private static partial Regex RequirementId();
}

/// <summary>A branch of an agent: agent/backend-developer/REQ-007-003, and -r2 for a second try.</summary>
public sealed partial record AgentBranch(string Agent, string Scope, int Number, int Try)
{
    public string Name => $"agent/{Agent}/{Scope}-{Number:000}{(Try > 1 ? $"-r{Try}" : "")}";

    public static AgentBranch? Parse(string name)
    {
        var m = Pattern().Match(name.StartsWith("refs/heads/", StringComparison.Ordinal) ? name[11..] : name);
        return m.Success
            ? new(m.Groups["agent"].Value, m.Groups["scope"].Value, int.Parse(m.Groups["number"].Value),
                m.Groups["try"].Success ? int.Parse(m.Groups["try"].Value) : 1)
            : null;
    }

    [GeneratedRegex(@"\Aagent/(?<agent>[a-z-]+)/(?<scope>REQ-[0-9]{3}|task)-(?<number>[0-9]{3})(-r(?<try>[0-9]{1,2}))?\z")]
    private static partial Regex Pattern();
}

public static partial class Yaml
{
    private static readonly IDeserializer Reader = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public static T Read<T>(string text) where T : new() => Reader.Deserialize<T>(text) ?? new T();

    public static (T Meta, string Body) Frontmatter<T>(string text) where T : new()
    {
        var m = Front().Match(text);
        return m.Success
            ? (Read<T>(m.Groups["meta"].Value), m.Groups["body"].Value)
            : throw new FormatException("The file does not start with '---' and YAML.");
    }

    [GeneratedRegex(@"\A---\r?\n(?<meta>.*?)\r?\n---\r?\n(?<body>.*)\z", RegexOptions.Singleline)]
    private static partial Regex Front();
}
