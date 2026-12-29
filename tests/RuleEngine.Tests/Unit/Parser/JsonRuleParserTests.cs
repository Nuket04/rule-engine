using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Engine;
using RuleEngine.Parser;
using Xunit;

namespace RuleEngine.Tests.Unit.Parser;

public sealed class JsonRuleParserTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly RuleEvaluator _evaluator = new();

    [Fact]
    public void Parse_ShouldLoadFixtureAndEvaluateAgainstSampleExpenseRequest()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        var json = File.ReadAllText(fixturePath);

        var ruleSet = _parser.Parse(json);

        Assert.Equal("1.0", ruleSet.Version);
        Assert.Equal(ConflictPolicy.DenyOverrides, ruleSet.ConflictPolicy);
        Assert.Equal(2, ruleSet.Rules.Count);
        Assert.Equal("R-001", ruleSet.Rules[0].Id);
        Assert.Equal(RuleDecision.Deny, ruleSet.Rules[0].Action.Decision);
        Assert.Equal("R-002", ruleSet.Rules[1].Id);
        Assert.Equal(RuleDecision.RequireApproval, ruleSet.Rules[1].Action.Decision);
        Assert.Equal("EngineeringManager", ruleSet.Rules[1].Action.ApproverRole);

        var request = new ExpenseRequest(
            RequestId: "EXP-2026-0042",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: true
        );

        var traces = _evaluator.EvaluateRules(ruleSet, new ObjectRuleContext(request));

        Assert.Equal(2, traces.Count);
        Assert.False(traces[0].Matched);
        Assert.Equal("R-001", traces[0].RuleId);
        Assert.Contains("hasReceipt(true) eq false: FAIL", traces[0].Details);

        Assert.True(traces[1].Matched);
        Assert.Equal("R-002", traces[1].RuleId);
        Assert.Contains("department(Engineering) in [Engineering,Platform]: PASS", traces[1].Details);
        Assert.Contains("amount(18500) gt 10000: PASS", traces[1].Details);
        Assert.Contains("not(requesterRole(SeniorDeveloper) eq VP: FAIL): PASS", traces[1].Details);
    }

    [Fact]
    public void Parse_ShouldThrowRuleParseException_WhenJsonIsInvalid()
    {
        Assert.Throws<RuleParseException>(() => _parser.Parse("{ invalid json"));
    }

    [Fact]
    public void Parse_ShouldThrowRuleParseException_WhenConditionIsAmbiguous()
    {
        const string ambiguousJson = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-BAD",
              "name": "Bozuk Kural",
              "priority": 10,
              "condition": {
                "all": [],
                "any": []
              },
              "action": {
                "decision": "DENY",
                "reason": "Test"
              }
            }
          ]
        }
        """;

        Assert.Throws<RuleParseException>(() => _parser.Parse(ambiguousJson));
    }
}
