using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Rule;
using RuleEngine.Parser;
using Xunit;

namespace RuleEngine.Tests.Unit.Parser;

public sealed class RuleSetValidatorTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly RuleSetValidator _validator = new();

    [Fact]
    public void ParseAndValidate_ShouldPass_ForValidSampleFixture()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        var json = File.ReadAllText(fixturePath);

        var ruleSet = _parser.ParseAndValidate(json);

        Assert.Equal(2, ruleSet.Rules.Count);
    }

    [Fact]
    public void Validate_ShouldRejectUnknownOperator()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-UNKNOWN",
              "name": "Bilinmeyen Operatör",
              "priority": 10,
              "condition": { "field": "amount", "operator": "magic_op", "value": 100 },
              "action": { "decision": "DENY", "reason": "Test" }
            }
          ]
        }
        """;

        var ex = Assert.Throws<RuleValidationException>(() => _parser.ParseAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Code == "UNKNOWN_OPERATOR" && e.Path == "rules[0].condition.operator");
    }

    [Fact]
    public void Validate_ShouldRejectEmptyAllAndAnyBlocks()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-EMPTY-ALL",
              "name": "Boş All",
              "priority": 10,
              "condition": { "all": [] },
              "action": { "decision": "DENY", "reason": "Test" }
            },
            {
              "id": "R-EMPTY-ANY",
              "name": "Boş Any",
              "priority": 5,
              "condition": { "any": [] },
              "action": { "decision": "DENY", "reason": "Test" }
            }
          ]
        }
        """;

        var ex = Assert.Throws<RuleValidationException>(() => _parser.ParseAndValidate(json));

        Assert.Equal(2, ex.Errors.Count);
        Assert.All(ex.Errors, e => Assert.Equal("EMPTY_COMPOSITE", e.Code));
    }

    [Fact]
    public void Validate_ShouldRejectNestingExceedingMaxDepth()
    {
        // Depth 11: 10 adet iç içe NotCondition + 1 adet LeafCondition
        ConditionNode node = new LeafCondition("amount", "gt", 100m);
        for (var i = 0; i < 10; i++)
        {
            node = new NotCondition(node);
        }

        var rule = new RuleDefinition("R-DEEP", "Derin Kural", 10, node, new RuleAction(RuleDecision.Deny, "Deep"));
        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { rule });

        var errors = _validator.Validate(ruleSet);

        Assert.Contains(errors, e => e.Code == "MAX_DEPTH_EXCEEDED");
    }

    [Fact]
    public void Validate_ShouldRejectRuleExceedingMaxNodes()
    {
        var children = Enumerable.Range(0, 6)
            .Select(i => (ConditionNode)new LeafCondition("amount", "gt", i))
            .ToArray();

        var rule = new RuleDefinition(
            "R-WIDE",
            "Çok Düğümlü Kural",
            10,
            new AllCondition(children),
            new RuleAction(RuleDecision.Deny, "Wide"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { rule });
        var strictValidator = new RuleSetValidator(options: new RuleValidationOptions(MaxDepth: 10, MaxNodesPerRule: 5));

        var errors = strictValidator.Validate(ruleSet);

        Assert.Single(errors);
        Assert.Equal("MAX_NODES_EXCEEDED", errors[0].Code);
    }

    [Fact]
    public void Validate_ShouldRejectDuplicateRuleIdsAndMissingApproverRole()
    {
        var r1 = new RuleDefinition(
            "R-DUP",
            "İlk Kural",
            10,
            new LeafCondition("amount", "gt", 100m),
            new RuleAction(RuleDecision.RequireApproval, "Onay gerekli", ApproverRole: null));

        var r2 = new RuleDefinition(
            "r-dup",
            "Yinelenen ID",
            5,
            new LeafCondition("amount", "gt", 200m),
            new RuleAction(RuleDecision.Deny, "Ret"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { r1, r2 });

        var errors = _validator.Validate(ruleSet);

        Assert.Contains(errors, e => e.Code == "MISSING_APPROVER_ROLE");
        Assert.Contains(errors, e => e.Code == "DUPLICATE_RULE_ID");
    }
}
