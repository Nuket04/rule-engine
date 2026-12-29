using RuleEngine.Domain.Rule;
using RuleEngine.Pipeline;

namespace RuleEngine.Simulation;

/// <summary>
/// İki kural seti versiyonunu (baseline vs candidate) aynı talep veri seti üzerinde
/// yan etkisiz (dry-run) olarak çalıştırıp karar ve onay rolü değişikliklerini raporlar.
/// </summary>
public sealed class DiffSimulator
{
    private readonly ApprovalPipeline _pipeline;

    public DiffSimulator(ApprovalPipeline? pipeline = null)
    {
        _pipeline = pipeline ?? new ApprovalPipeline();
    }

    public SimulationReport Compare(
        RuleSet baselineRuleSet,
        RuleSet candidateRuleSet,
        IEnumerable<SimulationCase> cases)
    {
        ArgumentNullException.ThrowIfNull(baselineRuleSet);
        ArgumentNullException.ThrowIfNull(candidateRuleSet);
        ArgumentNullException.ThrowIfNull(cases);

        var totalCases = 0;
        var changedItems = new List<SimulationDiffItem>();
        var transitions = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var simCase in cases)
        {
            totalCases++;

            var baselineResult = _pipeline.Execute(baselineRuleSet, simCase.Context);
            var candidateResult = _pipeline.Execute(candidateRuleSet, simCase.Context);

            var decisionChanged = baselineResult.Decision != candidateResult.Decision;
            var rolesChanged = !AreRolesEqual(baselineResult.ApproverRoles, candidateResult.ApproverRoles);

            if (!decisionChanged && !rolesChanged)
            {
                continue;
            }

            changedItems.Add(new SimulationDiffItem(
                CaseId: simCase.CaseId,
                Baseline: baselineResult,
                Candidate: candidateResult,
                DecisionChanged: decisionChanged,
                ApproverRolesChanged: rolesChanged));

            if (decisionChanged)
            {
                var key = $"{baselineResult.Decision} -> {candidateResult.Decision}";
                transitions[key] = transitions.TryGetValue(key, out var count) ? count + 1 : 1;
            }
        }

        return new SimulationReport(
            BaselineVersion: baselineRuleSet.Version,
            CandidateVersion: candidateRuleSet.Version,
            TotalCases: totalCases,
            UnchangedCount: totalCases - changedItems.Count,
            ChangedCount: changedItems.Count,
            DecisionTransitions: transitions,
            ChangedItems: changedItems);
    }

    private static bool AreRolesEqual(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        var leftSet = new HashSet<string>(left, StringComparer.OrdinalIgnoreCase);
        return right.All(leftSet.Contains);
    }
}
