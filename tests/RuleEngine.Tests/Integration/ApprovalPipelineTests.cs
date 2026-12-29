using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class ApprovalPipelineTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly ApprovalPipeline _pipeline = new();

    private RuleSet LoadSampleRuleSet()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        return _parser.Parse(File.ReadAllText(fixturePath));
    }

    [Fact]
    public void Execute_ShouldReturnRequireApprovalWithFullTrace_ForSampleExpenseRequest()
    {
        var ruleSet = LoadSampleRuleSet();
        var request = new ExpenseRequest(
            RequestId: "EXP-2026-0042",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: true
        );

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.RequireApproval, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "EngineeringManager" }, result.ApproverRoles);
        Assert.Equal(new[] { "R-002" }, result.MatchedRuleIds);
        Assert.Equal(2, result.Trace.Count);
        Assert.False(result.Trace[0].Matched);
        Assert.True(result.Trace[1].Matched);
    }

    [Fact]
    public void Execute_ShouldShortCircuitOnDeny_WithoutEvaluatingLowerPriorityRules()
    {
        var ruleSet = LoadSampleRuleSet();
        var requestWithoutReceipt = new ExpenseRequest(
            RequestId: "EXP-2026-0043",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: false
        );

        var result = _pipeline.Execute(ruleSet, requestWithoutReceipt);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Empty(result.ApproverRoles);
        Assert.Equal(new[] { "R-001" }, result.MatchedRuleIds);
        // R-001 (priority 100) DENY ile kısa devre yaptığı için R-002 (priority 50) değerlendirilmemelidir.
        Assert.Single(result.Trace);
        Assert.Equal("R-001", result.Trace[0].RuleId);
        Assert.True(result.Trace[0].Matched);
    }

    [Fact]
    public void Execute_ShouldApplyDefaultDeny_WhenRuleSetIsEmpty()
    {
        var emptyRuleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, Array.Empty<RuleDefinition>());
        var request = new ExpenseRequest("EXP-0001", 100m, "TRY", "HR", "Specialist", false, true);

        var result = _pipeline.Execute(emptyRuleSet, request);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Empty(result.MatchedRuleIds);
        Assert.Empty(result.Trace);
    }

    [Fact]
    public void Execute_ShouldApplyDefaultDeny_WhenNoRuleMatches()
    {
        var ruleSet = LoadSampleRuleSet();
        var smallMarketingRequest = new ExpenseRequest(
            RequestId: "EXP-2026-0044",
            Amount: 1500m,
            Currency: "TRY",
            Department: "Marketing",
            RequesterRole: "Specialist",
            IsWeekend: false,
            HasReceipt: true
        );

        var result = _pipeline.Execute(ruleSet, smallMarketingRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Empty(result.MatchedRuleIds);
        Assert.Equal(2, result.Trace.Count);
        Assert.All(result.Trace, t => Assert.False(t.Matched));
    }

    [Fact]
    public void Execute_ShouldEvaluateRulesInDescendingPriorityOrder()
    {
        var lowPriorityAllow = new RuleDefinition(
            Id: "R-LOW",
            Name: "Düşük Öncelikli İzin",
            Priority: 10,
            Condition: new LeafCondition("amount", "gt", 100m),
            Action: new RuleAction(RuleDecision.Allow, "İzin verildi"));

        var highPriorityDeny = new RuleDefinition(
            Id: "R-HIGH",
            Name: "Yüksek Öncelikli Ret",
            Priority: 200,
            Condition: new LeafCondition("isWeekend", "eq", true),
            Action: new RuleAction(RuleDecision.Deny, "Hafta sonu masrafı reddedildi"));

        // Kural listesinde düşük öncelikli kural önce tanımlansa bile yüksek öncelikli kural önce çalışmalıdır.
        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { lowPriorityAllow, highPriorityDeny });
        var request = new ExpenseRequest("EXP-0045", 500m, "TRY", "Engineering", "Developer", true, true);

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.Equal(new[] { "R-HIGH" }, result.MatchedRuleIds);
        Assert.Single(result.Trace);
        Assert.Equal("R-HIGH", result.Trace[0].RuleId);
    }

    [Fact]
    public void Execute_ShouldCollectDistinctApproverRoles_WhenMultipleApprovalRulesMatch()
    {
        var managerApproval = new RuleDefinition(
            Id: "R-MGR",
            Name: "Yönetici Onayı",
            Priority: 80,
            Condition: new LeafCondition("amount", "gt", 10000m),
            Action: new RuleAction(RuleDecision.RequireApproval, "Yönetici onayı gerekli", "EngineeringManager"));

        var financeApproval = new RuleDefinition(
            Id: "R-FIN",
            Name: "Finans Onayı",
            Priority: 60,
            Condition: new LeafCondition("amount", "gt", 15000m),
            Action: new RuleAction(RuleDecision.RequireApproval, "Finans onayı gerekli", "FinanceDirector"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { financeApproval, managerApproval });
        var request = new ExpenseRequest("EXP-0046", 20000m, "TRY", "Engineering", "Lead", false, true);

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.RequireApproval, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "EngineeringManager", "FinanceDirector" }, result.ApproverRoles);
        Assert.Equal(new[] { "R-MGR", "R-FIN" }, result.MatchedRuleIds);
    }

    [Fact]
    public void Execute_ShouldReturnAllow_WhenOnlyAllowRulesMatch()
    {
        var allowRule = new RuleDefinition(
            Id: "R-ALLOW",
            Name: "Faturalı Küçük Masraf Otomatik Onay",
            Priority: 50,
            Condition: new AllCondition(new ConditionNode[]
            {
                new LeafCondition("hasReceipt", "eq", true),
                new LeafCondition("currency", "eq", "TRY")
            }),
            Action: new RuleAction(RuleDecision.Allow, "Otomatik onaylandı"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { allowRule });
        var request = new ExpenseRequest("EXP-0047", 400m, "TRY", "Engineering", "Developer", false, true);

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.Allow, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Empty(result.ApproverRoles);
        Assert.Equal(new[] { "R-ALLOW" }, result.MatchedRuleIds);
    }
}
