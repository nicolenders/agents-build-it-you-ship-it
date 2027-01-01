namespace Tracker.Api.Tests;

/// <summary>The contract with the frontend is a file, so that a change is visible in a pull request (ADR-001).</summary>
public sealed class ContractTests(TrackerApp app)
{
    [Fact]
    public async Task The_file_openapi_json_is_up_to_date()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Tracker.slnx")))
        {
            folder = folder.Parent!;
        }

        var file = Path.Combine(folder.FullName, "openapi.json");
        var current = (await app.CreateClient().GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken)).ReplaceLineEndings("\n").TrimEnd() + "\n";
        if (Environment.GetEnvironmentVariable("UPDATE_CONTRACT") == "1")
        {
            await File.WriteAllTextAsync(file, current, TestContext.Current.CancellationToken);
        }

        var committed = File.Exists(file) ? await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken) : "";
        Assert.True(committed == current, "The API has changed. Run the tests with UPDATE_CONTRACT=1 and generate the types of the frontend again.");
    }
}
