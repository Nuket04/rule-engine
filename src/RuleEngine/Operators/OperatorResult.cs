namespace RuleEngine.Operators;

public sealed record OperatorResult(bool IsMatch, string? FailureReason = null)
{
    public static OperatorResult Pass() => new(true);

    public static OperatorResult Fail(string? reason = null) => new(false, reason);
}
