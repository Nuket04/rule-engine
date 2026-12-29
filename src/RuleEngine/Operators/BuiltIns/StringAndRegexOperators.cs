using System.Collections;
using System.Text.RegularExpressions;

namespace RuleEngine.Operators.BuiltIns;

public sealed class ContainsOperator : IOperatorStrategy
{
    public string Name => "contains";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is string actualString)
        {
            if (expectedValue is not string substring)
            {
                return OperatorResult.Fail("TYPE_MISMATCH");
            }

            return actualString.Contains(substring, StringComparison.Ordinal)
                ? OperatorResult.Pass()
                : OperatorResult.Fail();
        }

        if (actualValue is IEnumerable sequence)
        {
            foreach (var item in sequence)
            {
                if (NumericTypeHelper.AreStrictlyEqual(item, expectedValue, out _))
                {
                    return OperatorResult.Pass();
                }
            }

            return OperatorResult.Fail();
        }

        return OperatorResult.Fail("TYPE_MISMATCH");
    }
}

public sealed class StartsWithOperator : IOperatorStrategy
{
    public string Name => "startsWith";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is not string actualString || expectedValue is not string prefix)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actualString.StartsWith(prefix, StringComparison.Ordinal)
            ? OperatorResult.Pass()
            : OperatorResult.Fail();
    }
}

/// <summary>
/// ReDoS (catastrophic backtracking) saldırılarına karşı kısa zaman aşımı korumalı regex operatörü.
/// </summary>
public sealed class RegexOperator : IOperatorStrategy
{
    private readonly TimeSpan _timeout;

    public RegexOperator(TimeSpan? timeout = null)
    {
        var effectiveTimeout = timeout ?? TimeSpan.FromMilliseconds(100);
        if (effectiveTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), "Regex timeout must be positive.");
        }

        _timeout = effectiveTimeout;
    }

    public string Name => "regex";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is not string input || expectedValue is not string pattern)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        try
        {
            var matched = Regex.IsMatch(input, pattern, RegexOptions.CultureInvariant, _timeout);
            return matched ? OperatorResult.Pass() : OperatorResult.Fail();
        }
        catch (RegexMatchTimeoutException)
        {
            return OperatorResult.Fail("REGEX_TIMEOUT");
        }
        catch (ArgumentException)
        {
            return OperatorResult.Fail("INVALID_REGEX");
        }
    }
}
