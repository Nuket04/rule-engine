using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;

namespace RuleEngine.Simulation;

public sealed record SimulationCase(string CaseId, IRuleContext Context)
{
    public static SimulationCase FromObject(string caseId, object contextObject) =>
        new(caseId, new ObjectRuleContext(contextObject));

    public static SimulationCase FromJson(string caseId, string json) =>
        new(caseId, JsonRuleContext.FromJson(json));
}

public sealed record SimulationDiffItem(
    string CaseId,
    EvaluationResult Baseline,
    EvaluationResult Candidate,
    bool DecisionChanged,
    bool ApproverRolesChanged
)
{
    public bool HasImpact => DecisionChanged || ApproverRolesChanged;
}

public sealed record SimulationReport(
    string BaselineVersion,
    string CandidateVersion,
    int TotalCases,
    int UnchangedCount,
    int ChangedCount,
    IReadOnlyDictionary<string, int> DecisionTransitions,
    IReadOnlyList<SimulationDiffItem> ChangedItems
);
