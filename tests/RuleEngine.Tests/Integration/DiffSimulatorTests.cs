using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Parser;
using RuleEngine.Simulation;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class DiffSimulatorTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly DiffSimulator _simulator = new();

    private RuleSet LoadV1RuleSet()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        return _parser.ParseAndValidate(File.ReadAllText(fixturePath));
    }

    [Fact]
    public void Compare_ShouldReportExactImpactAcross100SyntheticExpenseRequests()
    {
        var v1 = LoadV1RuleSet();

        // v2: 7000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir (v1'de 10000 idi)
        // ve 5000 TRY ve altı faturalı masraflar otomatik ALLOW edilir.
        const string v2Json = """
        {
          "version": "2.0",
          "conflictPolicy": "DENY_OVERRIDES",
          "rules": [
            {
              "id": "R-001",
              "name": "Faturasız Yüksek Tutar Reddi",
              "priority": 100,
              "condition": {
                "all": [
                  { "field": "amount", "operator": "gt", "value": 5000 },
                  { "field": "hasReceipt", "operator": "eq", "value": false }
                ]
              },
              "action": { "decision": "DENY", "reason": "5000 TRY üzeri faturasız masraf reddi." }
            },
            {
              "id": "R-002",
              "name": "Mühendislik Yönetici Onayı (Yeni Eşik)",
              "priority": 50,
              "condition": {
                "all": [
                  { "field": "department", "operator": "in", "value": ["Engineering", "Platform"] },
                  { "field": "amount", "operator": "gt", "value": 7000 },
                  { "not": { "field": "requesterRole", "operator": "eq", "value": "VP" } }
                ]
              },
              "action": {
                "decision": "REQUIRE_APPROVAL",
                "approverRole": "EngineeringManager",
                "reason": "7000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir."
              }
            },
            {
              "id": "R-003",
              "name": "Faturalı Küçük Masraf Otomatik Onay",
              "priority": 20,
              "condition": {
                "all": [
                  { "field": "amount", "operator": "lte", "value": 5000 },
                  { "field": "hasReceipt", "operator": "eq", "value": true }
                ]
              },
              "action": { "decision": "ALLOW", "reason": "5000 TRY ve altı faturalı masraf otomatik onay." }
            }
          ]
        }
        """;

        var v2 = _parser.ParseAndValidate(v2Json);

        // 100 deterministik sentetik talep: tutarlar 1000, 1200, 1400, ..., 20800 TRY
        var cases = Enumerable.Range(0, 100)
            .Select(i =>
            {
                var amount = 1000m + (i * 200m);
                var request = new ExpenseRequest(
                    RequestId: $"EXP-SIM-{i + 1:D4}",
                    Amount: amount,
                    Currency: "TRY",
                    Department: "Engineering",
                    RequesterRole: "SeniorDeveloper",
                    IsWeekend: false,
                    HasReceipt: true);

                return SimulationCase.FromObject(request.RequestId, request);
            })
            .ToArray();

        var report = _simulator.Compare(v1, v2, cases);

        Assert.Equal("1.0", report.BaselineVersion);
        Assert.Equal("2.0", report.CandidateVersion);
        Assert.Equal(100, report.TotalCases);
        Assert.Equal(100, report.ChangedCount + report.UnchangedCount);

        // 1000..5000 (21 adet: i=0..20) -> v1: DefaultDeny, v2: Allow
        Assert.Equal(21, report.DecisionTransitions["Deny -> Allow"]);
        // 7200..10000 (15 adet: i=31..45) -> v1: DefaultDeny, v2: RequireApproval
        Assert.Equal(15, report.DecisionTransitions["Deny -> RequireApproval"]);
        Assert.Equal(36, report.ChangedCount);
        Assert.Equal(64, report.UnchangedCount);
        Assert.All(report.ChangedItems, item =>
        {
            Assert.True(item.HasImpact);
            Assert.NotEmpty(item.Baseline.Trace);
            Assert.NotEmpty(item.Candidate.Trace);
        });
    }

    [Fact]
    public void Compare_ShouldReportZeroChanges_WhenBaselineAndCandidateAreIdentical()
    {
        var v1 = LoadV1RuleSet();
        var cases = new[]
        {
            SimulationCase.FromObject("EXP-1", new ExpenseRequest("EXP-1", 18500m, "TRY", "Engineering", "SeniorDeveloper", false, true)),
            SimulationCase.FromObject("EXP-2", new ExpenseRequest("EXP-2", 6000m, "TRY", "Engineering", "SeniorDeveloper", false, false))
        };

        var report = _simulator.Compare(v1, v1, cases);

        Assert.Equal(2, report.TotalCases);
        Assert.Equal(0, report.ChangedCount);
        Assert.Equal(2, report.UnchangedCount);
        Assert.Empty(report.ChangedItems);
        Assert.Empty(report.DecisionTransitions);
    }

    [Fact]
    public void Compare_ShouldDetectApproverRoleChange_EvenWhenDecisionRemainsRequireApproval()
    {
        var baseRule = new RuleDefinition(
            "R-1",
            "Onay",
            50,
            new LeafCondition("amount", "gt", 10000m),
            new RuleAction(RuleDecision.RequireApproval, "Yönetici onayı", "EngineeringManager"));

        var extraFinanceRule = new RuleDefinition(
            "R-2",
            "Ek Finans Onayı",
            40,
            new LeafCondition("amount", "gt", 15000m),
            new RuleAction(RuleDecision.RequireApproval, "Finans onayı", "FinanceDirector"));

        var v1 = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { baseRule });
        var v2 = new RuleSet("1.1", ConflictPolicy.DenyOverrides, new[] { baseRule, extraFinanceRule });

        var cases = new[]
        {
            SimulationCase.FromObject("EXP-BIG", new ExpenseRequest("EXP-BIG", 20000m, "TRY", "Engineering", "Lead", false, true))
        };

        var report = _simulator.Compare(v1, v2, cases);

        Assert.Equal(1, report.ChangedCount);
        Assert.Empty(report.DecisionTransitions);
        var diff = Assert.Single(report.ChangedItems);
        Assert.False(diff.DecisionChanged);
        Assert.True(diff.ApproverRolesChanged);
        Assert.Equal(new[] { "EngineeringManager" }, diff.Baseline.ApproverRoles);
        Assert.Equal(new[] { "EngineeringManager", "FinanceDirector" }, diff.Candidate.ApproverRoles);
    }
}
