using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Domain.Time;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class RuleVersioningAndClockTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0200",
        Amount: 4000m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "Developer",
        IsWeekend: false,
        HasReceipt: true);

    private readonly JsonRuleParser _parser = new();

    [Fact]
    public void Pipeline_ShouldSkipRuleOutsideEffectiveWindow_AndActivateOnExactBoundaries()
    {
        const string json = """
        {
          "version": "2.1",
          "conflictPolicy": "DENY_OVERRIDES",
          "rules": [
            {
              "id": "R-Q1-CAMPAIGN",
              "name": "Q1 Faturalı Masraf Otomatik Onay",
              "priority": 50,
              "effectiveFrom": "2026-01-01T00:00:00Z",
              "effectiveTo": "2026-03-31T23:59:59Z",
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Q1 otomatik onay politikası." }
            }
          ]
        }
        """;

        var ruleSet = _parser.ParseAndValidate(json);
        var clock = new FixedClock(new DateTimeOffset(2025, 12, 31, 23, 59, 59, TimeSpan.Zero));
        var pipeline = new ApprovalPipeline(clock: clock);

        // 1) Geçerlilik başlangıcından 1 saniye önce -> INACTIVE_RULE + default-deny
        var beforeResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Deny, beforeResult.Decision);
        Assert.True(beforeResult.DefaultApplied);
        Assert.Equal("2.1", beforeResult.RuleSetVersion);
        Assert.Single(beforeResult.Trace);
        Assert.Equal("INACTIVE_RULE", beforeResult.Trace[0].RootNode.FailureReason);

        // 2) Tam başlangıç sınırında -> ALLOW
        clock.UtcNow = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var startResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Allow, startResult.Decision);
        Assert.False(startResult.DefaultApplied);
        Assert.Equal("2.1", startResult.RuleSetVersion);

        // 3) Tam bitiş sınırında -> ALLOW
        clock.UtcNow = new DateTimeOffset(2026, 3, 31, 23, 59, 59, TimeSpan.Zero);
        var endResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Allow, endResult.Decision);

        // 4) Bitişten 1 saniye sonra -> INACTIVE_RULE + default-deny
        clock.UtcNow = new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);
        var afterResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Deny, afterResult.Decision);
        Assert.True(afterResult.DefaultApplied);
        Assert.Equal("INACTIVE_RULE", afterResult.Trace[0].RootNode.FailureReason);
    }

    [Fact]
    public void Pipeline_ShouldApplyDefaultDenyImmediately_WhenRuleSetItselfIsExpired()
    {
        const string json = """
        {
          "version": "1.5-legacy",
          "effectiveFrom": "2025-01-01T00:00:00Z",
          "effectiveTo": "2025-12-31T23:59:59Z",
          "rules": [
            {
              "id": "R-LEGACY",
              "name": "Eski İzin",
              "priority": 10,
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Eski kural." }
            }
          ]
        }
        """;

        var ruleSet = _parser.ParseAndValidate(json);
        var clock = new FixedClock(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var pipeline = new ApprovalPipeline(clock: clock);

        var result = pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Equal("1.5-legacy", result.RuleSetVersion);
        Assert.Empty(result.Trace);
    }

    [Fact]
    public void Validator_ShouldRejectInvertedEffectiveDateWindow()
    {
        const string json = """
        {
          "version": "1.0",
          "effectiveFrom": "2026-12-31T00:00:00Z",
          "effectiveTo": "2026-01-01T00:00:00Z",
          "rules": [
            {
              "id": "R-BAD-DATE",
              "name": "Ters Tarih Aralığı",
              "priority": 10,
              "effectiveFrom": "2026-06-01T00:00:00Z",
              "effectiveTo": "2026-05-01T00:00:00Z",
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Test" }
            }
          ]
        }
        """;

        var ex = Assert.Throws<RuleValidationException>(() => _parser.ParseAndValidate(json));

        Assert.Equal(2, ex.Errors.Count);
        Assert.All(ex.Errors, e => Assert.Equal("INVALID_EFFECTIVE_WINDOW", e.Code));
    }

    [Fact]
    public void Parser_ShouldThrowRuleParseException_WhenEffectiveDateFormatIsInvalid()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-MALFORMED-DATE",
              "name": "Bozuk Tarih",
              "priority": 10,
              "effectiveFrom": "not-a-date",
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Test" }
            }
          ]
        }
        """;

        Assert.Throws<RuleParseException>(() => _parser.Parse(json));
    }
}
