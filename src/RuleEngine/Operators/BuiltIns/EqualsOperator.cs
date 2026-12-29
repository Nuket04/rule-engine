namespace RuleEngine.Operators.BuiltIns;

public sealed class EqualsOperator : IOperatorStrategy
{
    public string Name => "eq";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        var isEqual = NumericTypeHelper.AreStrictlyEqual(actualValue, expectedValue, out var typeMismatch);

        if (typeMismatch)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return isEqual ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}
