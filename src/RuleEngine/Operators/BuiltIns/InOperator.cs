using System.Collections;

namespace RuleEngine.Operators.BuiltIns;

public sealed class InOperator : IOperatorStrategy
{
    public string Name => "in";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (expectedValue is null || expectedValue is string || expectedValue is not IEnumerable candidates)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        foreach (var candidate in candidates)
        {
            if (NumericTypeHelper.AreStrictlyEqual(actualValue, candidate, out _))
            {
                return OperatorResult.Pass();
            }
        }

        return OperatorResult.Fail();
    }
}
