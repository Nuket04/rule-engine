using System.Text.Json;
using RuleEngine.Cli;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class CliApplicationTests
{
    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void EvaluateCommand_ShouldOutputDecisionAndTraceJson()
    {
        var rulesPath = Path.Combine(RepoRoot, "samples", "rules-v1.json");
        var inputPath = Path.Combine(RepoRoot, "samples", "request.json");

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = CliApplication.Run(
            new[] { "evaluate", "--rules", rulesPath, "--input", inputPath },
            stdout,
            stderr);

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());

        using var doc = JsonDocument.Parse(stdout.ToString());
        Assert.Equal("REQUIRE_APPROVAL", doc.RootElement.GetProperty("decision").GetString());
        Assert.Equal("1.0", doc.RootElement.GetProperty("ruleSetVersion").GetString());
        Assert.Equal("EngineeringManager", doc.RootElement.GetProperty("approverRoles")[0].GetString());
        Assert.Equal("R-002", doc.RootElement.GetProperty("matchedRuleIds")[0].GetString());
        Assert.Equal(2, doc.RootElement.GetProperty("trace").GetArrayLength());
    }

    [Fact]
    public void DiffCommand_ShouldOutputImpactAnalysisJson()
    {
        var oldPath = Path.Combine(RepoRoot, "samples", "rules-v1.json");
        var newPath = Path.Combine(RepoRoot, "samples", "rules-v2.json");
        var datasetPath = Path.Combine(RepoRoot, "samples", "dataset.json");

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = CliApplication.Run(
            new[] { "diff", "--old", oldPath, "--new", newPath, "--dataset", datasetPath },
            stdout,
            stderr);

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());

        using var doc = JsonDocument.Parse(stdout.ToString());
        Assert.Equal("1.0", doc.RootElement.GetProperty("baselineVersion").GetString());
        Assert.Equal("2.0", doc.RootElement.GetProperty("candidateVersion").GetString());
        Assert.Equal(4, doc.RootElement.GetProperty("totalCases").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("changedCount").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("unchangedCount").GetInt32());
    }

    [Fact]
    public void Run_ShouldReturnNonZero_WhenRequiredArgumentsAreMissingOrCommandIsUnknown()
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var missingArgsCode = CliApplication.Run(new[] { "evaluate", "--rules", "missing.json" }, stdout, stderr);
        Assert.Equal(1, missingArgsCode);
        Assert.Contains("--input", stderr.ToString());

        using var stderr2 = new StringWriter();
        var unknownCmdCode = CliApplication.Run(new[] { "unknown" }, stdout, stderr2);
        Assert.Equal(1, unknownCmdCode);
        Assert.Contains("Unknown command", stderr2.ToString());
    }
}
