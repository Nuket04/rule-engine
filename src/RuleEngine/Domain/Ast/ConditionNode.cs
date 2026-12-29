namespace RuleEngine.Domain.Ast;

public abstract record ConditionNode;

public sealed record LeafCondition(
    string Field,
    string Operator,
    object? Value
) : ConditionNode;

public sealed record AllCondition(
    IReadOnlyList<ConditionNode> Children
) : ConditionNode;

public sealed record AnyCondition(
    IReadOnlyList<ConditionNode> Children
) : ConditionNode;

public sealed record NotCondition(
    ConditionNode Inner
) : ConditionNode;
