namespace RuleEngine.Domain.Result;

public sealed record NodeTrace(
    string NodeType,
    bool Matched,
    string Summary,
    string? FailureReason = null,
    IReadOnlyList<NodeTrace>? Children = null
);

public sealed record RuleTrace(
    string RuleId,
    string RuleName,
    bool Matched,
    string Details,
    NodeTrace RootNode
);
