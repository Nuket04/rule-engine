using RuleEngine.Domain.Rule;
using RuleEngine.Pipeline;

namespace RuleEngine.Engine;

/// <summary>
/// Başlangıçta bir kez doğrulanıp öncelik/politika sırasına dizilmiş, tekrar kullanılabilir immutable kural seti.
/// </summary>
public sealed class CompiledRuleSet
{
    public CompiledRuleSet(RuleSet ruleSet)
    {
        RuleSet = ruleSet ?? throw new ArgumentNullException(nameof(ruleSet));
        Strategy = ConflictResolutionStrategies.Get(ruleSet.ConflictPolicy);
        OrderedRules = Strategy.OrderRules(ruleSet.Rules);
    }

    public RuleSet RuleSet { get; }

    public IConflictResolutionStrategy Strategy { get; }

    public IReadOnlyList<RuleDefinition> OrderedRules { get; }
}
