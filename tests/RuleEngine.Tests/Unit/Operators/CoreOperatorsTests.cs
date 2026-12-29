using RuleEngine.Domain.Context;
using RuleEngine.Operators;
using Xunit;

namespace RuleEngine.Tests.Unit.Operators;

public sealed class CoreOperatorsTests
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

    private readonly OperatorRegistry _registry = OperatorRegistry.CreateDefault();

    [Fact]
    public void Eq_ShouldPass_WhenValuesMatchWithSameOrNumericType()
    {
        var eq = _registry.GetRequired("eq");

        Assert.True(eq.Evaluate(SampleRequest.HasReceipt, true).IsMatch);
        Assert.True(eq.Evaluate(SampleRequest.Currency, "TRY").IsMatch);
        Assert.True(eq.Evaluate(SampleRequest.Amount, 18500).IsMatch);
        Assert.False(eq.Evaluate(SampleRequest.HasReceipt, false).IsMatch);
    }

    [Fact]
    public void Eq_ShouldFailWithTypeMismatch_WhenComparingStringAndNumber()
    {
        var eq = _registry.GetRequired("eq");

        var result = eq.Evaluate("18500", 18500);

        Assert.False(result.IsMatch);
        Assert.Equal("TYPE_MISMATCH", result.FailureReason);
    }

    [Fact]
    public void Gt_ShouldCompareNumericValuesStrictly_AndRejectNonNumericTypes()
    {
        var gt = _registry.GetRequired("gt");

        Assert.True(gt.Evaluate(SampleRequest.Amount, 10000).IsMatch);
        Assert.False(gt.Evaluate(SampleRequest.Amount, 18500).IsMatch);
        Assert.False(gt.Evaluate(SampleRequest.Amount, 20000).IsMatch);

        var mismatch = gt.Evaluate("100", 50);
        Assert.False(mismatch.IsMatch);
        Assert.Equal("TYPE_MISMATCH", mismatch.FailureReason);
    }

    [Fact]
    public void In_ShouldMatchElementInCollection_AndRejectStringAsCollection()
    {
        var inOp = _registry.GetRequired("in");
        var allowedDepartments = new[] { "Engineering", "Platform" };

        Assert.True(inOp.Evaluate(SampleRequest.Department, allowedDepartments).IsMatch);
        Assert.False(inOp.Evaluate("Finance", allowedDepartments).IsMatch);

        var stringAsCollection = inOp.Evaluate("E", "Engineering");
        Assert.False(stringAsCollection.IsMatch);
        Assert.Equal("TYPE_MISMATCH", stringAsCollection.FailureReason);
    }

    [Fact]
    public void Registry_ShouldResolveCaseInsensitively_AndThrowForUnknownOperator()
    {
        Assert.True(_registry.Contains("EQ"));
        Assert.True(_registry.Contains("gt"));
        Assert.True(_registry.Contains("IN"));

        Assert.Throws<KeyNotFoundException>(() => _registry.GetRequired("unknown_op"));
    }
}
