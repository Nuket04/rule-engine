using System.Text.Encodings.Web;
using System.Text.Json;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Engine;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using RuleEngine.Simulation;

namespace RuleEngine.Cli;

public static class CliApplication
{
    private static readonly JsonSerializerOptions JsonOutputOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length == 0 || IsHelpFlag(args[0]))
        {
            PrintUsage(stdout);
            return 0;
        }

        var command = args[0].Trim().ToLowerInvariant();
        var options = ParseOptions(args.Skip(1).ToArray());

        try
        {
            return command switch
            {
                "evaluate" => RunEvaluate(options, stdout, stderr),
                "diff" => RunDiff(options, stdout, stderr),
                _ => Fail($"Unknown command '{args[0]}'. Use '--help' to see available commands.", stderr)
            };
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or IOException or RuleParseException or RuleValidationException or JsonException or ArgumentException)
        {
            return Fail(ex.Message, stderr);
        }
    }

    private static int RunEvaluate(Dictionary<string, string> options, TextWriter stdout, TextWriter stderr)
    {
        if (!TryGetRequiredOption(options, "--rules", out var rulesPath, stderr) ||
            !TryGetRequiredOption(options, "--input", out var inputPath, stderr))
        {
            return 1;
        }

        var rulesJson = File.ReadAllText(rulesPath);
        var inputJson = File.ReadAllText(inputPath);

        var parser = new JsonRuleParser();
        var compiled = new CompiledRuleSet(parser.ParseAndValidate(rulesJson));
        var context = JsonRuleContext.FromJson(inputJson);

        var pipeline = new ApprovalPipeline();
        var result = pipeline.Execute(compiled, context);

        var payload = new
        {
            decision = FormatDecision(result.Decision),
            ruleSetVersion = result.RuleSetVersion,
            approverRoles = result.ApproverRoles,
            matchedRuleIds = result.MatchedRuleIds,
            reasons = result.Reasons,
            defaultApplied = result.DefaultApplied,
            trace = result.Trace.Select(t => new
            {
                ruleId = t.RuleId,
                ruleName = t.RuleName,
                matched = t.Matched,
                details = t.Details
            })
        };

        stdout.WriteLine(JsonSerializer.Serialize(payload, JsonOutputOptions));
        return 0;
    }

    private static int RunDiff(Dictionary<string, string> options, TextWriter stdout, TextWriter stderr)
    {
        if (!TryGetRequiredOption(options, "--old", out var oldPath, stderr) ||
            !TryGetRequiredOption(options, "--new", out var newPath, stderr) ||
            !TryGetRequiredOption(options, "--dataset", out var datasetPath, stderr))
        {
            return 1;
        }

        var parser = new JsonRuleParser();
        var baseline = parser.ParseAndValidate(File.ReadAllText(oldPath));
        var candidate = parser.ParseAndValidate(File.ReadAllText(newPath));

        var cases = LoadDatasetCases(File.ReadAllText(datasetPath));
        var simulator = new DiffSimulator();
        var report = simulator.Compare(baseline, candidate, cases);

        var payload = new
        {
            baselineVersion = report.BaselineVersion,
            candidateVersion = report.CandidateVersion,
            totalCases = report.TotalCases,
            unchangedCount = report.UnchangedCount,
            changedCount = report.ChangedCount,
            decisionTransitions = report.DecisionTransitions,
            changedItems = report.ChangedItems.Select(item => new
            {
                caseId = item.CaseId,
                decisionChanged = item.DecisionChanged,
                approverRolesChanged = item.ApproverRolesChanged,
                baselineDecision = FormatDecision(item.Baseline.Decision),
                candidateDecision = FormatDecision(item.Candidate.Decision),
                baselineApproverRoles = item.Baseline.ApproverRoles,
                candidateApproverRoles = item.Candidate.ApproverRoles
            })
        };

        stdout.WriteLine(JsonSerializer.Serialize(payload, JsonOutputOptions));
        return 0;
    }

    private static IReadOnlyList<SimulationCase> LoadDatasetCases(string datasetJson)
    {
        using var document = JsonDocument.Parse(datasetJson);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Dataset JSON root must be an array of request objects.");
        }

        var cases = new List<SimulationCase>();
        var index = 1;
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var context = JsonRuleContext.FromElement(item);
            var caseId = TryReadCaseId(context) ?? $"case-{index:D4}";
            cases.Add(new SimulationCase(caseId, context));
            index++;
        }

        return cases;
    }

    private static string? TryReadCaseId(IRuleContext context)
    {
        if (context.TryGetValue("requestId", out var reqId) && reqId is string s1 && !string.IsNullOrWhiteSpace(s1))
        {
            return s1;
        }

        if (context.TryGetValue("id", out var id) && id is string s2 && !string.IsNullOrWhiteSpace(s2))
        {
            return s2;
        }

        return null;
    }

    private static Dictionary<string, string> ParseOptions(string[] tokens)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < tokens.Length; i++)
        {
            var key = tokens[i];
            if (!key.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            if (i + 1 < tokens.Length && !tokens[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                map[key] = tokens[i + 1];
                i++;
            }
            else
            {
                map[key] = string.Empty;
            }
        }

        return map;
    }

    private static bool TryGetRequiredOption(
        Dictionary<string, string> options,
        string name,
        out string value,
        TextWriter stderr)
    {
        if (options.TryGetValue(name, out var found) && !string.IsNullOrWhiteSpace(found))
        {
            value = found;
            return true;
        }

        stderr.WriteLine($"Error: Missing required option '{name}'.");
        value = string.Empty;
        return false;
    }

    private static string FormatDecision(RuleDecision decision) => decision switch
    {
        RuleDecision.Allow => "ALLOW",
        RuleDecision.Deny => "DENY",
        RuleDecision.RequireApproval => "REQUIRE_APPROVAL",
        _ => decision.ToString().ToUpperInvariant()
    };

    private static bool IsHelpFlag(string token) =>
        token is "-h" or "--help" or "help";

    private static int Fail(string message, TextWriter stderr)
    {
        stderr.WriteLine($"Error: {message}");
        return 1;
    }

    private static void PrintUsage(TextWriter stdout)
    {
        stdout.WriteLine("RuleEngine CLI");
        stdout.WriteLine("Usage:");
        stdout.WriteLine("  evaluate --rules <rules.json> --input <request.json>");
        stdout.WriteLine("  diff     --old <v1.json> --new <v2.json> --dataset <dataset.json>");
    }
}
