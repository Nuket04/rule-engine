using RuleEngine.Domain.Result;

namespace RuleEngine.Pipeline;

public interface IApprovalHandler
{
    IApprovalHandler SetNext(IApprovalHandler next);

    EvaluationResult Handle(PipelineContext context);
}

public abstract class ApprovalHandlerBase : IApprovalHandler
{
    private IApprovalHandler? _next;

    public IApprovalHandler SetNext(IApprovalHandler next)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        return next;
    }

    public abstract EvaluationResult Handle(PipelineContext context);

    protected EvaluationResult PassToNext(PipelineContext context)
    {
        if (_next is null)
        {
            return EvaluationResult.DefaultDeny(context.Traces.ToArray());
        }

        return _next.Handle(context);
    }
}
