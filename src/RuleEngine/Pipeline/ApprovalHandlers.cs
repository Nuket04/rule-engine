using RuleEngine.Domain.Result;
using RuleEngine.Engine;

namespace RuleEngine.Pipeline;

/// <summary>
/// Boş kural setinde güvenli varsayılan (default-deny) kararını anında uygular.
/// </summary>
public sealed class EmptyRuleSetHandler : ApprovalHandlerBase
{
    public override EvaluationResult Handle(PipelineContext context)
    {
        if (context.OrderedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(
                Array.Empty<RuleTrace>(),
                "RuleSet is empty; default-deny policy applied.",
                context.RuleSet.Version);
        }

        return PassToNext(context);
    }
}

/// <summary>
/// Kural setinin kendi geçerlilik tarih aralığı dışında olması durumunda default-deny uygular.
/// </summary>
public sealed class RuleSetEffectiveWindowHandler : ApprovalHandlerBase
{
    public override EvaluationResult Handle(PipelineContext context)
    {
        if (!context.RuleSet.IsEffectiveAt(context.EvaluatedAt))
        {
            return EvaluationResult.DefaultDeny(
                Array.Empty<RuleTrace>(),
                $"RuleSet version '{context.RuleSet.Version}' is not active at {context.EvaluatedAt:O}; default-deny policy applied.",
                context.RuleSet.Version);
        }

        return PassToNext(context);
    }
}

/// <summary>
/// Kuralları seçili çakışma stratejisinin sırasıyla değerlendirir ve strateji kısa devre isterse durur.
/// </summary>
public sealed class RuleEvaluationHandler : ApprovalHandlerBase
{
    private readonly RuleEvaluator _evaluator;

    public RuleEvaluationHandler(RuleEvaluator evaluator)
    {
        _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
    }

    public override EvaluationResult Handle(PipelineContext context)
    {
        foreach (var rule in context.OrderedRules)
        {
            var trace = _evaluator.EvaluateRule(rule, context.EvaluationContext, context.EvaluatedAt);
            context.Traces.Add(trace);

            if (!trace.Matched)
            {
                continue;
            }

            context.MatchedRules.Add(rule);

            if (context.Strategy.ShouldShortCircuit(rule))
            {
                break;
            }
        }

        return PassToNext(context);
    }
}

/// <summary>
/// Eşleşen kuralları seçili çakışma çözümleme stratejisiyle nihai karara bağlar.
/// </summary>
public sealed class DecisionResolutionHandler : ApprovalHandlerBase
{
    public override EvaluationResult Handle(PipelineContext context)
    {
        var result = context.Strategy.Resolve(context.MatchedRules.ToArray(), context.Traces.ToArray());
        return result with { RuleSetVersion = context.RuleSet.Version };
    }
}
