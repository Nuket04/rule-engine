using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;

namespace RuleEngine.Pipeline;

public interface IConflictResolutionStrategy
{
    ConflictPolicy Policy { get; }

    IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules);

    bool ShouldShortCircuit(RuleDefinition matchedRule);

    EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces);
}

public static class ConflictResolutionStrategies
{
    private static readonly IReadOnlyDictionary<ConflictPolicy, IConflictResolutionStrategy> Strategies =
        new Dictionary<ConflictPolicy, IConflictResolutionStrategy>
        {
            [ConflictPolicy.DenyOverrides] = new DenyOverridesStrategy(),
            [ConflictPolicy.FirstMatch] = new FirstMatchStrategy(),
            [ConflictPolicy.HighestPriority] = new HighestPriorityStrategy(),
            [ConflictPolicy.CollectAll] = new CollectAllStrategy()
        };

    public static IConflictResolutionStrategy Get(ConflictPolicy policy)
    {
        if (Strategies.TryGetValue(policy, out var strategy))
        {
            return strategy;
        }

        throw new NotSupportedException($"Unsupported conflict policy: {policy}");
    }
}

/// <summary>
/// Öncelik sırasıyla değerlendirir; herhangi bir DENY kuralı eşleşirse kısa devre yapar ve tüm diğer kararları ezer.
/// </summary>
public sealed class DenyOverridesStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.DenyOverrides;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.OrderByDescending(r => r.Priority).ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) =>
        matchedRule.Action.Decision == RuleDecision.Deny;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var denyRules = matchedRules.Where(r => r.Action.Decision == RuleDecision.Deny).ToArray();
        if (denyRules.Length > 0)
        {
            return new EvaluationResult(
                Decision: RuleDecision.Deny,
                ApproverRoles: Array.Empty<string>(),
                MatchedRuleIds: denyRules.Select(r => r.Id).ToArray(),
                Reasons: CollectReasons(denyRules),
                DefaultApplied: false,
                Trace: traces);
        }

        var approvalRules = matchedRules.Where(r => r.Action.Decision == RuleDecision.RequireApproval).ToArray();
        if (approvalRules.Length > 0)
        {
            return new EvaluationResult(
                Decision: RuleDecision.RequireApproval,
                ApproverRoles: CollectApproverRoles(approvalRules),
                MatchedRuleIds: matchedRules.Select(r => r.Id).ToArray(),
                Reasons: CollectReasons(matchedRules),
                DefaultApplied: false,
                Trace: traces);
        }

        return new EvaluationResult(
            Decision: RuleDecision.Allow,
            ApproverRoles: Array.Empty<string>(),
            MatchedRuleIds: matchedRules.Select(r => r.Id).ToArray(),
            Reasons: CollectReasons(matchedRules),
            DefaultApplied: false,
            Trace: traces);
    }

    internal static string[] CollectReasons(IEnumerable<RuleDefinition> rules) =>
        rules.Select(r => r.Action.Reason)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .ToArray();

    internal static string[] CollectApproverRoles(IEnumerable<RuleDefinition> rules) =>
        rules.Select(r => r.Action.ApproverRole)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

/// <summary>
/// Kuralları tanımlandıkları sırayla değerlendirir; ilk eşleşen kuralın kararını uygular ve kısa devre yapar.
/// </summary>
public sealed class FirstMatchStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.FirstMatch;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) => true;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var winner = matchedRules[0];
        return SingleRuleResult(winner, traces);
    }

    internal static EvaluationResult SingleRuleResult(RuleDefinition winner, IReadOnlyList<RuleTrace> traces) =>
        new(
            Decision: winner.Action.Decision,
            ApproverRoles: winner.Action.Decision == RuleDecision.RequireApproval &&
                           !string.IsNullOrWhiteSpace(winner.Action.ApproverRole)
                ? new[] { winner.Action.ApproverRole! }
                : Array.Empty<string>(),
            MatchedRuleIds: new[] { winner.Id },
            Reasons: string.IsNullOrWhiteSpace(winner.Action.Reason)
                ? Array.Empty<string>()
                : new[] { winner.Action.Reason },
            DefaultApplied: false,
            Trace: traces);
}

/// <summary>
/// Kuralları azalan öncelik sırasıyla değerlendirir; en yüksek öncelikli ilk eşleşen kuralın kararını uygular.
/// </summary>
public sealed class HighestPriorityStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.HighestPriority;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.OrderByDescending(r => r.Priority).ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) => true;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var winner = matchedRules[0];
        return FirstMatchStrategy.SingleRuleResult(winner, traces);
    }
}

/// <summary>
/// Kısa devre yapmadan tüm kuralları değerlendirir; eşleşen tüm kural ID'lerini, gerekçeleri ve onay rollerini toplar.
/// Nihai karar önceliği güvenli tarafta kalacak şekilde DENY > REQUIRE_APPROVAL > ALLOW olarak belirlenir.
/// </summary>
public sealed class CollectAllStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.CollectAll;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.OrderByDescending(r => r.Priority).ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) => false;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var decision = matchedRules.Any(r => r.Action.Decision == RuleDecision.Deny)
            ? RuleDecision.Deny
            : matchedRules.Any(r => r.Action.Decision == RuleDecision.RequireApproval)
                ? RuleDecision.RequireApproval
                : RuleDecision.Allow;

        return new EvaluationResult(
            Decision: decision,
            ApproverRoles: DenyOverridesStrategy.CollectApproverRoles(matchedRules),
            MatchedRuleIds: matchedRules.Select(r => r.Id).ToArray(),
            Reasons: DenyOverridesStrategy.CollectReasons(matchedRules),
            DefaultApplied: false,
            Trace: traces);
    }
}
