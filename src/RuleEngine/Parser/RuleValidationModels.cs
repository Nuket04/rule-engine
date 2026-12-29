namespace RuleEngine.Parser;

public sealed record RuleValidationOptions(
    int MaxDepth = 10,
    int MaxNodesPerRule = 100,
    bool RejectEmptyComposite = true,
    bool RejectDuplicateRuleIds = true
);

public sealed record RuleValidationError(
    string Code,
    string Path,
    string Message
);

public sealed class RuleValidationException : Exception
{
    public RuleValidationException(IReadOnlyList<RuleValidationError> errors)
        : base(BuildMessage(errors))
    {
        Errors = errors ?? throw new ArgumentNullException(nameof(errors));
    }

    public IReadOnlyList<RuleValidationError> Errors { get; }

    private static string BuildMessage(IReadOnlyList<RuleValidationError> errors)
    {
        if (errors is null || errors.Count == 0)
        {
            return "RuleSet validation failed.";
        }

        var details = string.Join("; ", errors.Select(e => $"[{e.Code}] {e.Path}: {e.Message}"));
        return $"RuleSet validation failed with {errors.Count} error(s): {details}";
    }
}
