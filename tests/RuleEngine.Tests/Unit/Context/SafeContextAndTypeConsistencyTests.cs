using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Engine;
using RuleEngine.Operators;
using Xunit;

namespace RuleEngine.Tests.Unit.Context;

public sealed class SafeContextAndTypeConsistencyTests
{
    private sealed record DepartmentInfo(string Code, string Name);
    private sealed record UserInfo(string FullName, DepartmentInfo? Department);
    private sealed record NestedRequest(string RequestId, decimal Amount, UserInfo? User, string? ReceiptNumber);

    private readonly RuleEvaluator _evaluator = new();
    private readonly OperatorRegistry _registry = OperatorRegistry.CreateDefault();

    [Fact]
    public void ObjectRuleContext_ShouldReadNestedDotNotation_CaseInsensitively()
    {
        var request = new NestedRequest(
            RequestId: "EXP-NEST-1",
            Amount: 12000m,
            User: new UserInfo("Ada Lovelace", new DepartmentInfo("ENG-01", "Engineering")),
            ReceiptNumber: null);

        var context = new ObjectRuleContext(request);

        Assert.True(context.TryGetValue("user.department.code", out var code));
        Assert.Equal("ENG-01", code);

        Assert.True(context.TryGetValue("USER.Department.Name", out var name));
        Assert.Equal("Engineering", name);

        // Final property exists with null value -> TryGetValue returns true, value is null.
        Assert.True(context.TryGetValue("receiptNumber", out var receipt));
        Assert.Null(receipt);
    }

    [Fact]
    public void ObjectRuleContext_ShouldReturnFieldMissing_WhenIntermediateNodeIsNullOrPathIsMalformed()
    {
        var requestWithNullDept = new NestedRequest(
            RequestId: "EXP-NEST-2",
            Amount: 12000m,
            User: new UserInfo("Grace Hopper", Department: null),
            ReceiptNumber: "RCP-1");

        var context = new ObjectRuleContext(requestWithNullDept);

        var trace = _evaluator.EvaluateNode(
            new LeafCondition("user.department.code", "eq", "ENG-01"),
            context);

        Assert.False(trace.Matched);
        Assert.Equal("FIELD_MISSING", trace.FailureReason);

        Assert.False(context.TryGetValue("", out _));
        Assert.False(context.TryGetValue("   ", out _));
        Assert.False(context.TryGetValue("user..code", out _));
        Assert.False(context.TryGetValue(".amount", out _));
        Assert.False(context.TryGetValue("amount.", out _));
    }

    [Fact]
    public void JsonRuleContext_ShouldEvaluateNestedJsonPayload_WithoutExceptions()
    {
        const string json = """
        {
          "requestId": "EXP-JSON-99",
          "amount": 25000,
          "user": {
            "role": "StaffEngineer",
            "department": {
              "code": "PLAT-02"
            }
          },
          "optionalNote": null
        }
        """;

        var context = JsonRuleContext.FromJson(json);

        var condition = new AllCondition(new ConditionNode[]
        {
            new LeafCondition("user.department.code", "in", new[] { "ENG-01", "PLAT-02" }),
            new LeafCondition("amount", "gt", 20000m),
            new LeafCondition("optionalNote", "eq", null)
        });

        var trace = _evaluator.EvaluateNode(condition, context);

        Assert.True(trace.Matched);
        Assert.Contains("user.department.code(PLAT-02) in [ENG-01,PLAT-02]: PASS", trace.Summary);
        Assert.Contains("optionalNote(null) eq null: PASS", trace.Summary);

        var missingTrace = _evaluator.EvaluateNode(
            new LeafCondition("user.manager.email", "eq", "boss@example.com"),
            context);

        Assert.False(missingTrace.Matched);
        Assert.Equal("FIELD_MISSING", missingTrace.FailureReason);
    }

    [Theory]
    [InlineData("eq", "100", 100)]
    [InlineData("eq", true, 1)]
    [InlineData("eq", "true", true)]
    [InlineData("gt", "100", 50)]
    [InlineData("gt", true, 0)]
    [InlineData("gt", null, 50)]
    [InlineData("gt", 50, null)]
    [InlineData("in", "ENG", "ENG")]
    public void Operators_ShouldFailWithTypeMismatch_OnIncompatibleTypes(
        string opName,
        object? actual,
        object? expected)
    {
        var op = _registry.GetRequired(opName);

        var result = op.Evaluate(actual, expected);

        Assert.False(result.IsMatch);
        Assert.Equal("TYPE_MISMATCH", result.FailureReason);
    }

    [Fact]
    public void NumericComparisons_ShouldHandleCrossNumericTypesAndSpecialFloatsSafely()
    {
        var eq = _registry.GetRequired("eq");
        var gt = _registry.GetRequired("gt");

        Assert.True(eq.Evaluate(18500, 18500m).IsMatch);
        Assert.True(eq.Evaluate(18500L, 18500.0).IsMatch);
        Assert.True(eq.Evaluate(null, null).IsMatch);
        Assert.False(eq.Evaluate(null, "TRY").IsMatch);

        var nanResult = gt.Evaluate(double.NaN, 10);
        Assert.False(nanResult.IsMatch);
        Assert.Equal("TYPE_MISMATCH", nanResult.FailureReason);

        var infResult = gt.Evaluate(double.PositiveInfinity, 10);
        Assert.False(infResult.IsMatch);
        Assert.Equal("TYPE_MISMATCH", infResult.FailureReason);
    }
}
