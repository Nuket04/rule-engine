using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;

namespace RuleEngine.Pipeline;

public sealed class PipelineContext
{
    public PipelineContext(
        RuleSet ruleSet,
        IRuleContext evaluationContext,
        IConflictResolutionStrategy strategy,
        DateTimeOffset evaluatedAt,
        IReadOnlyList<RuleDefinition>? preOrderedRules = null)
    {
        RuleSet = ruleSet ?? throw new ArgumentNullException(nameof(ruleSet));
        EvaluationContext = evaluationContext ?? throw new ArgumentNullException(nameof(evaluationContext));
        Strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        EvaluatedAt = evaluatedAt;
        OrderedRules = preOrderedRules ?? strategy.OrderRules(ruleSet.Rules);
    }

    public RuleSet RuleSet { get; }

    public IRuleContext EvaluationContext { get; }

    public IConflictResolutionStrategy Strategy { get; }

    public DateTimeOffset EvaluatedAt { get; }

    public IReadOnlyList<RuleDefinition> OrderedRules { get; }

    public List<RuleTrace> Traces { get; } = new();

    public List<RuleDefinition> MatchedRules { get; } = new();
}
