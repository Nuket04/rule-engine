using RuleEngine.Operators;
using RuleEngine.Operators.BuiltIns;
using RuleEngine.Parser;
using Xunit;

namespace RuleEngine.Tests.Unit.Operators;

public sealed class ExtendedOperatorsTests
{
    private readonly OperatorRegistry _registry = OperatorRegistry.CreateDefault();

    [Theory]
    [InlineData("neq", "TRY", "USD", true, null)]
    [InlineData("neq", "TRY", "TRY", false, null)]
    [InlineData("neq", "100", 100, false, "TYPE_MISMATCH")]
    [InlineData("gte", 100, 100, true, null)]
    [InlineData("gte", 101, 100, true, null)]
    [InlineData("gte", 99, 100, false, null)]
    [InlineData("lt", 99, 100, true, null)]
    [InlineData("lt", 100, 100, false, null)]
    [InlineData("lte", 100, 100, true, null)]
    [InlineData("lte", 101, 100, false, null)]
    [InlineData("contains", "SeniorDeveloper", "Developer", true, null)]
    [InlineData("contains", "SeniorDeveloper", "Manager", false, null)]
    [InlineData("contains", "SeniorDeveloper", 123, false, "TYPE_MISMATCH")]
    [InlineData("startsWith", "EXP-2026-0042", "EXP-2026", true, null)]
    [InlineData("startsWith", "EXP-2026-0042", "INV-", false, null)]
    [InlineData("startsWith", 2026, "20", false, "TYPE_MISMATCH")]
    [InlineData("regex", "EXP-2026-0042", "^EXP-\\d{4}-\\d{4}$", true, null)]
    [InlineData("regex", "INV-2026-0042", "^EXP-\\d{4}-\\d{4}$", false, null)]
    [InlineData("regex", "EXP-2026-0042", "[unclosed", false, "INVALID_REGEX")]
    public void BuiltInOperators_ShouldEvaluateParametricCasesCorrectly(
        string opName,
        object? actual,
        object? expected,
        bool expectedMatch,
        string? expectedFailureReason)
    {
        var op = _registry.GetRequired(opName);

        var result = op.Evaluate(actual, expected);

        Assert.Equal(expectedMatch, result.IsMatch);
        Assert.Equal(expectedFailureReason, result.FailureReason);
    }

    [Fact]
    public void Between_ShouldEvaluateInclusiveNumericRange_AndValidateBounds()
    {
        var between = _registry.GetRequired("between");

        Assert.True(between.Evaluate(5000m, new object[] { 5000, 10000 }).IsMatch);
        Assert.True(between.Evaluate(7500m, new object[] { 5000, 10000 }).IsMatch);
        Assert.True(between.Evaluate(10000m, new object[] { 5000, 10000 }).IsMatch);
        Assert.False(between.Evaluate(10001m, new object[] { 5000, 10000 }).IsMatch);

        var invalidRange = between.Evaluate(7500m, new object[] { 10000, 5000 });
        Assert.False(invalidRange.IsMatch);
        Assert.Equal("INVALID_RANGE", invalidRange.FailureReason);

        var badBounds = between.Evaluate(7500m, new object[] { 5000 });
        Assert.False(badBounds.IsMatch);
        Assert.Equal("TYPE_MISMATCH", badBounds.FailureReason);
    }

    [Fact]
    public void Contains_ShouldSupportCollectionMembershipAsWellAsStrings()
    {
        var contains = _registry.GetRequired("contains");
        var tags = new[] { "travel", "urgent", "client-facing" };

        Assert.True(contains.Evaluate(tags, "urgent").IsMatch);
        Assert.False(contains.Evaluate(tags, "internal").IsMatch);
    }

    [Fact]
    public void Regex_ShouldFailSafelyWithTimeout_OnCatastrophicBacktrackingInput()
    {
        var regex = new RegexOperator(TimeSpan.FromMilliseconds(20));
        var adversarialInput = new string('a', 35) + "!";

        var result = regex.Evaluate(adversarialInput, "^(a+)+$");

        Assert.False(result.IsMatch);
        Assert.Equal("REGEX_TIMEOUT", result.FailureReason);
    }

    [Fact]
    public void Validator_ShouldAcceptAllNewlyRegisteredBuiltInOperators()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-EXT",
              "name": "Genişletilmiş Operatörler",
              "priority": 10,
              "condition": {
                "all": [
                  { "field": "amount", "operator": "between", "value": [1000, 5000] },
                  { "field": "currency", "operator": "neq", "value": "BTC" },
                  { "field": "requestId", "operator": "startsWith", "value": "EXP-" },
                  { "field": "requestId", "operator": "regex", "value": "^EXP-\\d{4}-\\d{4}$" },
                  { "field": "requesterRole", "operator": "contains", "value": "Dev" }
                ]
              },
              "action": { "decision": "ALLOW", "reason": "Geçerli" }
            }
          ]
        }
        """;

        var parser = new JsonRuleParser();
        var ruleSet = parser.ParseAndValidate(json);

        Assert.Single(ruleSet.Rules);
    }
}
