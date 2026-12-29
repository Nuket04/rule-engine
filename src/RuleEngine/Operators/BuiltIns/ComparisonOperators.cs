using System.Collections;

namespace RuleEngine.Operators.BuiltIns;

public sealed class NotEqualsOperator : IOperatorStrategy
{
    public string Name => "neq";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        var isEqual = NumericTypeHelper.AreStrictlyEqual(actualValue, expectedValue, out var typeMismatch);

        if (typeMismatch)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return !isEqual ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class GreaterThanOrEqualOperator : IOperatorStrategy
{
    public string Name => "gte";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expected))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual >= expected ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class LessThanOperator : IOperatorStrategy
{
    public string Name => "lt";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expected))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual < expected ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class LessThanOrEqualOperator : IOperatorStrategy
{
    public string Name => "lte";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expected))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual <= expected ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class BetweenOperator : IOperatorStrategy
{
    public string Name => "between";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        if (expectedValue is null || expectedValue is string || expectedValue is not IEnumerable range)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        var bounds = range.Cast<object?>().ToArray();
        if (bounds.Length != 2 ||
            !NumericTypeHelper.TryToDecimal(bounds[0], out var min) ||
            !NumericTypeHelper.TryToDecimal(bounds[1], out var max))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        if (min > max)
        {
            return OperatorResult.Fail("INVALID_RANGE");
        }

        return actual >= min && actual <= max ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}
