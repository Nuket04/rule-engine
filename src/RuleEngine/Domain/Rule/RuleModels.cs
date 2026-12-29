namespace RuleEngine.Domain.Rule;

public enum RuleDecision
{
    Allow,
    Deny,
    RequireApproval
}

public enum ConflictPolicy
{
    DenyOverrides,
    FirstMatch,
    HighestPriority,
    CollectAll
}

public sealed record RuleAction(
    RuleDecision Decision,
    string Reason,
    string? ApproverRole = null
);

public sealed record RuleDefinition(
    string Id,
    string Name,
    int Priority,
    Ast.ConditionNode Condition,
    RuleAction Action,
    DateTimeOffset? EffectiveFrom = null,
    DateTimeOffset? EffectiveTo = null
)
{
    public bool IsEffectiveAt(DateTimeOffset timestamp)
    {
        if (EffectiveFrom.HasValue && timestamp < EffectiveFrom.Value)
        {
            return false;
        }

        if (EffectiveTo.HasValue && timestamp > EffectiveTo.Value)
        {
            return false;
        }

        return true;
    }
}

public sealed record RuleSet(
    string Version,
    ConflictPolicy ConflictPolicy,
    IReadOnlyList<RuleDefinition> Rules,
    DateTimeOffset? EffectiveFrom = null,
    DateTimeOffset? EffectiveTo = null
)
{
    public bool IsEffectiveAt(DateTimeOffset timestamp)
    {
        if (EffectiveFrom.HasValue && timestamp < EffectiveFrom.Value)
        {
            return false;
        }

        if (EffectiveTo.HasValue && timestamp > EffectiveTo.Value)
        {
            return false;
        }

        return true;
    }
}
