using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Engine;
using Xunit;

namespace RuleEngine.Tests.Unit.Engine;

public sealed class ConditionEvaluatorTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0042",
        Amount: 18500m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "SeniorDeveloper",
        IsWeekend: false,
        HasReceipt: true
    );

    private readonly RuleEvaluator _evaluator = new();

    [Fact]
    public void AllCondition_ShouldFailAndExplainEachChild_WhenOneSubConditionFails()
    {
        var condition = new AllCondition(new ConditionNode[]
        {
            new LeafCondition("amount", "gt", 5000m),
            new LeafCondition("hasReceipt", "eq", false)
        });

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.False(trace.Matched);
        Assert.Equal("all", trace.NodeType);
        Assert.NotNull(trace.Children);
        Assert.Equal(2, trace.Children!.Count);
        Assert.True(trace.Children[0].Matched);
        Assert.False(trace.Children[1].Matched);
        Assert.Equal(
            "all -> [amount(18500) gt 5000: PASS, hasReceipt(true) eq false: FAIL]",
            trace.Summary);
    }

    [Fact]
    public void AnyCondition_ShouldPass_WhenAtLeastOneChildMatches()
    {
        var condition = new AnyCondition(new ConditionNode[]
        {
            new LeafCondition("isWeekend", "eq", true),
            new LeafCondition("department", "in", new[] { "Engineering", "Platform" })
        });

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.True(trace.Matched);
        Assert.Equal("any", trace.NodeType);
        Assert.Contains("isWeekend(false) eq true: FAIL", trace.Summary);
        Assert.Contains("department(Engineering) in [Engineering,Platform]: PASS", trace.Summary);
    }

    [Fact]
    public void NotCondition_ShouldInvertInnerResult()
    {
        var condition = new NotCondition(new LeafCondition("requesterRole", "eq", "VP"));

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.True(trace.Matched);
        Assert.Equal("not", trace.NodeType);
        Assert.Equal("not(requesterRole(SeniorDeveloper) eq VP: FAIL): PASS", trace.Summary);
    }

    [Fact]
    public void LeafCondition_ShouldFailSafelyWithFieldMissing_WhenFieldDoesNotExist()
    {
        var condition = new LeafCondition("nonExistentField", "eq", "X");

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.False(trace.Matched);
        Assert.Equal("FIELD_MISSING", trace.FailureReason);
        Assert.Contains("FIELD_MISSING", trace.Summary);
    }

    [Fact]
    public void EmptyCompositeCondition_ShouldFailSafely()
    {
        var emptyAll = _evaluator.EvaluateNode(new AllCondition(Array.Empty<ConditionNode>()), new ObjectRuleContext(SampleRequest));
        var emptyAny = _evaluator.EvaluateNode(new AnyCondition(Array.Empty<ConditionNode>()), new ObjectRuleContext(SampleRequest));

        Assert.False(emptyAll.Matched);
        Assert.Equal("EMPTY_COMPOSITE", emptyAll.FailureReason);
        Assert.False(emptyAny.Matched);
        Assert.Equal("EMPTY_COMPOSITE", emptyAny.FailureReason);
    }
}
