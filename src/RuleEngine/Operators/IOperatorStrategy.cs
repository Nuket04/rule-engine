namespace RuleEngine.Operators;

public interface IOperatorStrategy
{
    string Name { get; }

    OperatorResult Evaluate(object? actualValue, object? expectedValue);
}
