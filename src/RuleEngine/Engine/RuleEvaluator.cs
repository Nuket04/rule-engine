using System.Collections;
using System.Globalization;
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;
using RuleEngine.Domain.Time;
using RuleEngine.Operators;

namespace RuleEngine.Engine;

/// <summary>
/// Kural ağacını (Composite AST) yan etkisiz olarak değerlendirir ve açıklanabilir iz (trace) üretir.
/// </summary>
public sealed class RuleEvaluator
{
    private readonly OperatorRegistry _registry;
    private readonly IClock _clock;

    public RuleEvaluator(OperatorRegistry? registry = null, IClock? clock = null)
    {
        _registry = registry ?? OperatorRegistry.CreateDefault();
        _clock = clock ?? SystemClock.Instance;
    }

    public NodeTrace EvaluateNode(ConditionNode node, IRuleContext context)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(context);

        return node switch
        {
            LeafCondition leaf => EvaluateLeaf(leaf, context),
            AllCondition all => EvaluateAll(all, context),
            AnyCondition any => EvaluateAny(any, context),
            NotCondition not => EvaluateNot(not, context),
            _ => throw new NotSupportedException($"Unsupported condition node type: {node.GetType().Name}")
        };
    }

    public RuleTrace EvaluateRule(RuleDefinition rule, IRuleContext context, DateTimeOffset? evaluatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(context);

        var timestamp = evaluatedAt ?? _clock.UtcNow;
        if (!rule.IsEffectiveAt(timestamp))
        {
            var inactiveNode = new NodeTrace(
                NodeType: "rule",
                Matched: false,
                Summary: "SKIPPED (INACTIVE_RULE)",
                FailureReason: "INACTIVE_RULE");

            return new RuleTrace(
                RuleId: rule.Id,
                RuleName: rule.Name,
                Matched: false,
                Details: inactiveNode.Summary,
                RootNode: inactiveNode);
        }

        var rootTrace = EvaluateNode(rule.Condition, context);
        return new RuleTrace(
            RuleId: rule.Id,
            RuleName: rule.Name,
            Matched: rootTrace.Matched,
            Details: rootTrace.Summary,
            RootNode: rootTrace
        );
    }

    public IReadOnlyList<RuleTrace> EvaluateRules(RuleSet ruleSet, IRuleContext context, DateTimeOffset? evaluatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(ruleSet);
        ArgumentNullException.ThrowIfNull(context);

        var timestamp = evaluatedAt ?? _clock.UtcNow;
        var traces = new List<RuleTrace>(ruleSet.Rules.Count);
        foreach (var rule in ruleSet.Rules)
        {
            traces.Add(EvaluateRule(rule, context, timestamp));
        }

        return traces;
    }

    private NodeTrace EvaluateLeaf(LeafCondition leaf, IRuleContext context)
    {
        var expectedFormatted = FormatValue(leaf.Value);

        if (!context.TryGetValue(leaf.Field, out var actualValue))
        {
            return new NodeTrace(
                NodeType: "leaf",
                Matched: false,
                Summary: $"{leaf.Field}(<missing>) {leaf.Operator} {expectedFormatted}: FAIL (FIELD_MISSING)",
                FailureReason: "FIELD_MISSING"
            );
        }

        var actualFormatted = FormatValue(actualValue);

        if (!_registry.TryGet(leaf.Operator, out var strategy) || strategy is null)
        {
            return new NodeTrace(
                NodeType: "leaf",
                Matched: false,
                Summary: $"{leaf.Field}({actualFormatted}) {leaf.Operator} {expectedFormatted}: FAIL (UNKNOWN_OPERATOR)",
                FailureReason: "UNKNOWN_OPERATOR"
            );
        }

        var result = strategy.Evaluate(actualValue, leaf.Value);
        var status = result.IsMatch
            ? "PASS"
            : string.IsNullOrEmpty(result.FailureReason)
                ? "FAIL"
                : $"FAIL ({result.FailureReason})";

        return new NodeTrace(
            NodeType: "leaf",
            Matched: result.IsMatch,
            Summary: $"{leaf.Field}({actualFormatted}) {leaf.Operator} {expectedFormatted}: {status}",
            FailureReason: result.FailureReason
        );
    }

    private NodeTrace EvaluateAll(AllCondition all, IRuleContext context)
    {
        if (all.Children.Count == 0)
        {
            return new NodeTrace(
                NodeType: "all",
                Matched: false,
                Summary: "all -> []: FAIL (EMPTY_COMPOSITE)",
                FailureReason: "EMPTY_COMPOSITE",
                Children: Array.Empty<NodeTrace>()
            );
        }

        var childTraces = new List<NodeTrace>(all.Children.Count);
        var allMatched = true;

        foreach (var child in all.Children)
        {
            var childTrace = EvaluateNode(child, context);
            childTraces.Add(childTrace);
            if (!childTrace.Matched)
            {
                allMatched = false;
            }
        }

        var summary = $"all -> [{string.Join(", ", childTraces.Select(c => c.Summary))}]";
        return new NodeTrace(
            NodeType: "all",
            Matched: allMatched,
            Summary: summary,
            Children: childTraces
        );
    }

    private NodeTrace EvaluateAny(AnyCondition any, IRuleContext context)
    {
        if (any.Children.Count == 0)
        {
            return new NodeTrace(
                NodeType: "any",
                Matched: false,
                Summary: "any -> []: FAIL (EMPTY_COMPOSITE)",
                FailureReason: "EMPTY_COMPOSITE",
                Children: Array.Empty<NodeTrace>()
            );
        }

        var childTraces = new List<NodeTrace>(any.Children.Count);
        var anyMatched = false;

        foreach (var child in any.Children)
        {
            var childTrace = EvaluateNode(child, context);
            childTraces.Add(childTrace);
            if (childTrace.Matched)
            {
                anyMatched = true;
            }
        }

        var summary = $"any -> [{string.Join(", ", childTraces.Select(c => c.Summary))}]";
        return new NodeTrace(
            NodeType: "any",
            Matched: anyMatched,
            Summary: summary,
            Children: childTraces
        );
    }

    private NodeTrace EvaluateNot(NotCondition not, IRuleContext context)
    {
        var innerTrace = EvaluateNode(not.Inner, context);
        var matched = !innerTrace.Matched;
        var summary = $"not({innerTrace.Summary}): {(matched ? "PASS" : "FAIL")}";

        return new NodeTrace(
            NodeType: "not",
            Matched: matched,
            Summary: summary,
            Children: new[] { innerTrace }
        );
    }

    private static string FormatValue(object? value) => value switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        string s => s,
        IEnumerable sequence => $"[{string.Join(",", sequence.Cast<object?>().Select(FormatValue))}]",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };
}
