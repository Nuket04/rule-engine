namespace RuleEngine.Operators.BuiltIns;

internal static class NumericTypeHelper
{
    public static bool TryToDecimal(object? value, out decimal result)
    {
        switch (value)
        {
            case byte b:
                result = b;
                return true;
            case sbyte sb:
                result = sb;
                return true;
            case short s:
                result = s;
                return true;
            case ushort us:
                result = us;
                return true;
            case int i:
                result = i;
                return true;
            case uint ui:
                result = ui;
                return true;
            case long l:
                result = l;
                return true;
            case ulong ul:
                result = ul;
                return true;
            case decimal d:
                result = d;
                return true;
            case float f when !float.IsNaN(f) && !float.IsInfinity(f):
                try
                {
                    result = Convert.ToDecimal(f);
                    return true;
                }
                catch (OverflowException)
                {
                    result = default;
                    return false;
                }
            case double dbl when !double.IsNaN(dbl) && !double.IsInfinity(dbl):
                try
                {
                    result = Convert.ToDecimal(dbl);
                    return true;
                }
                catch (OverflowException)
                {
                    result = default;
                    return false;
                }
            default:
                result = default;
                return false;
        }
    }

    public static bool AreStrictlyEqual(object? left, object? right, out bool typeMismatch)
    {
        typeMismatch = false;

        if (left is null && right is null)
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        var leftIsNumeric = TryToDecimal(left, out var leftNumber);
        var rightIsNumeric = TryToDecimal(right, out var rightNumber);

        if (leftIsNumeric && rightIsNumeric)
        {
            return leftNumber == rightNumber;
        }

        if (leftIsNumeric != rightIsNumeric || left.GetType() != right.GetType())
        {
            typeMismatch = true;
            return false;
        }

        return Equals(left, right);
    }
}
