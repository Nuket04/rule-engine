using RuleEngine.Domain.Rule;

namespace RuleEngine.Domain.Result;

/// <summary>
/// Kural motorunun nihai kararı ve denetim (audit) amaçlı açıklanabilir izi.
/// </summary>
public sealed record EvaluationResult(
    RuleDecision Decision,
    IReadOnlyList<string> ApproverRoles,
    IReadOnlyList<string> MatchedRuleIds,
    IReadOnlyList<string> Reasons,
    bool DefaultApplied,
    IReadOnlyList<RuleTrace> Trace,
    string? RuleSetVersion = null
)
{
    public static EvaluationResult DefaultDeny(
        IReadOnlyList<RuleTrace> trace,
        string reason = "No rules matched; default-deny policy applied.",
        string? ruleSetVersion = null) =>
        new(
            Decision: RuleDecision.Deny,
            ApproverRoles: Array.Empty<string>(),
            MatchedRuleIds: Array.Empty<string>(),
            Reasons: new[] { reason },
            DefaultApplied: true,
            Trace: trace,
            RuleSetVersion: ruleSetVersion
        );
}
