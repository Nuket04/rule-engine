using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;
using RuleEngine.Domain.Time;
using RuleEngine.Engine;

namespace RuleEngine.Pipeline;

/// <summary>
/// Chain of Responsibility tabanlı onay ve karar hattı.
/// </summary>
public sealed class ApprovalPipeline
{
    private readonly IApprovalHandler _head;
    private readonly IClock _clock;

    public ApprovalPipeline(RuleEvaluator? evaluator = null, IClock? clock = null)
    {
        _clock = clock ?? SystemClock.Instance;
        var ruleEvaluator = evaluator ?? new RuleEvaluator(clock: _clock);

        var emptyHandler = new EmptyRuleSetHandler();
        var effectiveWindowHandler = new RuleSetEffectiveWindowHandler();
        var evaluationHandler = new RuleEvaluationHandler(ruleEvaluator);
        var resolutionHandler = new DecisionResolutionHandler();

        emptyHandler
            .SetNext(effectiveWindowHandler)
            .SetNext(evaluationHandler)
            .SetNext(resolutionHandler);

        _head = emptyHandler;
    }

    public EvaluationResult Execute(RuleSet ruleSet, IRuleContext context)
    {
        ArgumentNullException.ThrowIfNull(ruleSet);
        ArgumentNullException.ThrowIfNull(context);

        var strategy = ConflictResolutionStrategies.Get(ruleSet.ConflictPolicy);
        var pipelineContext = new PipelineContext(ruleSet, context, strategy, _clock.UtcNow);
        return _head.Handle(pipelineContext);
    }

    public EvaluationResult Execute(RuleSet ruleSet, object contextObject)
    {
        ArgumentNullException.ThrowIfNull(contextObject);
        return Execute(ruleSet, new ObjectRuleContext(contextObject));
    }

    public EvaluationResult Execute(CompiledRuleSet compiledRuleSet, IRuleContext context)
    {
        ArgumentNullException.ThrowIfNull(compiledRuleSet);
        ArgumentNullException.ThrowIfNull(context);

        var pipelineContext = new PipelineContext(
            compiledRuleSet.RuleSet,
            context,
            compiledRuleSet.Strategy,
            _clock.UtcNow,
            compiledRuleSet.OrderedRules);

        return _head.Handle(pipelineContext);
    }

    public EvaluationResult Execute(CompiledRuleSet compiledRuleSet, object contextObject)
    {
        ArgumentNullException.ThrowIfNull(contextObject);
        return Execute(compiledRuleSet, new ObjectRuleContext(contextObject));
    }
}
