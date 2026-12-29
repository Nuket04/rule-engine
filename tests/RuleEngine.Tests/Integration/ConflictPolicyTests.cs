using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Pipeline;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class ConflictPolicyTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0100",
        Amount: 15000m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "SeniorDeveloper",
        IsWeekend: true,
        HasReceipt: true);

    private readonly ApprovalPipeline _pipeline = new();

    private static RuleDefinition[] BuildConflictingRules() =>
        new[]
        {
            // Listede ilk sırada ama önceliği düşük (10)
            new RuleDefinition(
                Id: "R-ALLOW-FIRST",
                Name: "Faturalı Masraf İzni",
                Priority: 10,
                Condition: new LeafCondition("hasReceipt", "eq", true),
                Action: new RuleAction(RuleDecision.Allow, "Fatura mevcut.")),

            // Listede ikinci sırada, orta öncelikli (50)
            new RuleDefinition(
                Id: "R-APPROVAL-MID",
                Name: "Yüksek Tutar Yönetici Onayı",
                Priority: 50,
                Condition: new LeafCondition("amount", "gt", 10000m),
                Action: new RuleAction(RuleDecision.RequireApproval, "Yönetici onayı gerekir.", "EngineeringManager")),

            // Listede üçüncü sırada, en yüksek öncelikli (100)
            new RuleDefinition(
                Id: "R-DENY-HIGH",
                Name: "Hafta Sonu Reddi",
                Priority: 100,
                Condition: new LeafCondition("isWeekend", "eq", true),
                Action: new RuleAction(RuleDecision.Deny, "Hafta sonu harcaması yasaktır."))
        };

    [Fact]
    public void DenyOverrides_ShouldOverrideHigherPriorityAllow_WhenLowerPriorityDenyMatches()
    {
        var highPriorityAllow = new RuleDefinition(
            Id: "R-ALLOW-HIGH",
            Name: "Yüksek Öncelikli İzin",
            Priority: 200,
            Condition: new LeafCondition("hasReceipt", "eq", true),
            Action: new RuleAction(RuleDecision.Allow, "Fatura var."));

        var lowPriorityDeny = new RuleDefinition(
            Id: "R-DENY-LOW",
            Name: "Düşük Öncelikli Ret",
            Priority: 10,
            Condition: new LeafCondition("isWeekend", "eq", true),
            Action: new RuleAction(RuleDecision.Deny, "Hafta sonu reddi."));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { highPriorityAllow, lowPriorityDeny });

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.Equal(new[] { "R-DENY-LOW" }, result.MatchedRuleIds);
        Assert.Equal(2, result.Trace.Count);
    }

    [Fact]
    public void FirstMatch_ShouldUseDefinitionOrderAndShortCircuitOnFirstMatch()
    {
        var ruleSet = new RuleSet("1.0", ConflictPolicy.FirstMatch, BuildConflictingRules());

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Allow, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "R-ALLOW-FIRST" }, result.MatchedRuleIds);
        // İlk kural eşleştiği için diğer 2 kural değerlendirilmemelidir.
        Assert.Single(result.Trace);
    }

    [Fact]
    public void HighestPriority_ShouldIgnoreLowerPriorityDeny_WhenHigherPriorityAllowMatches()
    {
        var lowPriorityDeny = new RuleDefinition(
            Id: "R-DENY-LOW",
            Name: "Düşük Öncelikli Ret",
            Priority: 10,
            Condition: new LeafCondition("isWeekend", "eq", true),
            Action: new RuleAction(RuleDecision.Deny, "Hafta sonu reddi."));

        var highPriorityAllow = new RuleDefinition(
            Id: "R-ALLOW-HIGH",
            Name: "Yüksek Öncelikli İzin",
            Priority: 200,
            Condition: new LeafCondition("hasReceipt", "eq", true),
            Action: new RuleAction(RuleDecision.Allow, "VIP faturalı izin."));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.HighestPriority, new[] { lowPriorityDeny, highPriorityAllow });

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Allow, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "R-ALLOW-HIGH" }, result.MatchedRuleIds);
        Assert.Single(result.Trace);
    }

    [Fact]
    public void CollectAll_ShouldEvaluateEveryRuleWithoutShortCircuitAndAggregateResults()
    {
        var ruleSet = new RuleSet("1.0", ConflictPolicy.CollectAll, BuildConflictingRules());

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(3, result.Trace.Count);
        Assert.Equal(new[] { "R-DENY-HIGH", "R-APPROVAL-MID", "R-ALLOW-FIRST" }, result.MatchedRuleIds);
        Assert.Equal(new[] { "EngineeringManager" }, result.ApproverRoles);
        Assert.Equal(3, result.Reasons.Count);
    }

    [Theory]
    [InlineData(ConflictPolicy.DenyOverrides)]
    [InlineData(ConflictPolicy.FirstMatch)]
    [InlineData(ConflictPolicy.HighestPriority)]
    [InlineData(ConflictPolicy.CollectAll)]
    public void AllPolicies_ShouldApplyDefaultDeny_WhenNoRuleMatches(ConflictPolicy policy)
    {
        var nonMatchingRule = new RuleDefinition(
            Id: "R-NONE",
            Name: "Eşleşmeyen Kural",
            Priority: 10,
            Condition: new LeafCondition("currency", "eq", "EUR"),
            Action: new RuleAction(RuleDecision.Allow, "EUR izni."));

        var ruleSet = new RuleSet("1.0", policy, new[] { nonMatchingRule });

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Empty(result.MatchedRuleIds);
    }
}
