using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Rule;
using RuleEngine.Operators;

namespace RuleEngine.Parser;

/// <summary>
/// Kural setlerini yükleme anında (load-time) güvenlik ve tutarlılık sınırlarına karşı doğrular.
/// </summary>
public sealed class RuleSetValidator
{
    private readonly OperatorRegistry _registry;
    private readonly RuleValidationOptions _options;

    public RuleSetValidator(OperatorRegistry? registry = null, RuleValidationOptions? options = null)
    {
        _registry = registry ?? OperatorRegistry.CreateDefault();
        _options = options ?? new RuleValidationOptions();

        if (_options.MaxDepth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxDepth must be at least 1.");
        }

        if (_options.MaxNodesPerRule < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxNodesPerRule must be at least 1.");
        }
    }

    public IReadOnlyList<RuleValidationError> Validate(RuleSet ruleSet)
    {
        ArgumentNullException.ThrowIfNull(ruleSet);

        var errors = new List<RuleValidationError>();
        var seenRuleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (ruleSet.EffectiveFrom.HasValue &&
            ruleSet.EffectiveTo.HasValue &&
            ruleSet.EffectiveFrom.Value > ruleSet.EffectiveTo.Value)
        {
            errors.Add(new RuleValidationError(
                Code: "INVALID_EFFECTIVE_WINDOW",
                Path: "effectiveFrom",
                Message: "RuleSet 'effectiveFrom' cannot be later than 'effectiveTo'."));
        }

        for (var i = 0; i < ruleSet.Rules.Count; i++)
        {
            var rule = ruleSet.Rules[i];
            var rulePath = $"rules[{i}]";

            if (_options.RejectDuplicateRuleIds && !seenRuleIds.Add(rule.Id))
            {
                errors.Add(new RuleValidationError(
                    Code: "DUPLICATE_RULE_ID",
                    Path: $"{rulePath}.id",
                    Message: $"Duplicate rule id '{rule.Id}'."));
            }

            if (rule.Action.Decision == RuleDecision.RequireApproval &&
                string.IsNullOrWhiteSpace(rule.Action.ApproverRole))
            {
                errors.Add(new RuleValidationError(
                    Code: "MISSING_APPROVER_ROLE",
                    Path: $"{rulePath}.action.approverRole",
                    Message: $"Rule '{rule.Id}' requires approval but does not specify 'approverRole'."));
            }

            if (rule.EffectiveFrom.HasValue &&
                rule.EffectiveTo.HasValue &&
                rule.EffectiveFrom.Value > rule.EffectiveTo.Value)
            {
                errors.Add(new RuleValidationError(
                    Code: "INVALID_EFFECTIVE_WINDOW",
                    Path: $"{rulePath}.effectiveFrom",
                    Message: $"Rule '{rule.Id}' has 'effectiveFrom' later than 'effectiveTo'."));
            }

            var state = new TraversalState();
            ValidateNode(rule.Condition, $"{rulePath}.condition", depth: 1, state, errors);
        }

        return errors;
    }

    public void ValidateAndThrow(RuleSet ruleSet)
    {
        var errors = Validate(ruleSet);
        if (errors.Count > 0)
        {
            throw new RuleValidationException(errors);
        }
    }

    private void ValidateNode(
        ConditionNode node,
        string path,
        int depth,
        TraversalState state,
        List<RuleValidationError> errors)
    {
        state.NodeCount++;
        if (state.NodeCount > _options.MaxNodesPerRule)
        {
            if (!state.MaxNodesReported)
            {
                state.MaxNodesReported = true;
                errors.Add(new RuleValidationError(
                    Code: "MAX_NODES_EXCEEDED",
                    Path: path,
                    Message: $"Rule condition exceeds maximum allowed node count ({_options.MaxNodesPerRule})."));
            }

            return;
        }

        if (depth > _options.MaxDepth)
        {
            errors.Add(new RuleValidationError(
                Code: "MAX_DEPTH_EXCEEDED",
                Path: path,
                Message: $"Condition nesting depth ({depth}) exceeds maximum allowed depth ({_options.MaxDepth})."));
            return;
        }

        switch (node)
        {
            case LeafCondition leaf:
                if (string.IsNullOrWhiteSpace(leaf.Field))
                {
                    errors.Add(new RuleValidationError(
                        Code: "EMPTY_FIELD",
                        Path: $"{path}.field",
                        Message: "Leaf condition must define a non-empty 'field'."));
                }

                if (!_registry.Contains(leaf.Operator))
                {
                    errors.Add(new RuleValidationError(
                        Code: "UNKNOWN_OPERATOR",
                        Path: $"{path}.operator",
                        Message: $"Operator '{leaf.Operator}' is not registered."));
                }

                break;

            case AllCondition all:
                if (_options.RejectEmptyComposite && all.Children.Count == 0)
                {
                    errors.Add(new RuleValidationError(
                        Code: "EMPTY_COMPOSITE",
                        Path: $"{path}.all",
                        Message: "'all' condition block cannot be empty."));
                    return;
                }

                for (var i = 0; i < all.Children.Count; i++)
                {
                    ValidateNode(all.Children[i], $"{path}.all[{i}]", depth + 1, state, errors);
                }

                break;

            case AnyCondition any:
                if (_options.RejectEmptyComposite && any.Children.Count == 0)
                {
                    errors.Add(new RuleValidationError(
                        Code: "EMPTY_COMPOSITE",
                        Path: $"{path}.any",
                        Message: "'any' condition block cannot be empty."));
                    return;
                }

                for (var i = 0; i < any.Children.Count; i++)
                {
                    ValidateNode(any.Children[i], $"{path}.any[{i}]", depth + 1, state, errors);
                }

                break;

            case NotCondition not:
                ValidateNode(not.Inner, $"{path}.not", depth + 1, state, errors);
                break;

            default:
                errors.Add(new RuleValidationError(
                    Code: "UNSUPPORTED_NODE",
                    Path: path,
                    Message: $"Unsupported condition node type '{node.GetType().Name}'."));
                break;
        }
    }

    private sealed class TraversalState
    {
        public int NodeCount { get; set; }
        public bool MaxNodesReported { get; set; }
    }
}
