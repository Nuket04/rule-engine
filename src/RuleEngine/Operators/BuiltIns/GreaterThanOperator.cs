namespace RuleEngine.Operators.BuiltIns;

public sealed class GreaterThanOperator : IOperatorStrategy
{
    public string Name => "gt";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actualNumber) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expectedNumber))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actualNumber > expectedNumber
            ? OperatorResult.Pass()
            : OperatorResult.Fail();
    }
}
