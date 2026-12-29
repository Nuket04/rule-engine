using RuleEngine.Operators.BuiltIns;

namespace RuleEngine.Operators;

public sealed class OperatorRegistry
{
    private readonly Dictionary<string, IOperatorStrategy> _operators = new(StringComparer.OrdinalIgnoreCase);

    public OperatorRegistry Register(IOperatorStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);

        if (string.IsNullOrWhiteSpace(strategy.Name))
        {
            throw new ArgumentException("Operator name cannot be null or whitespace.", nameof(strategy));
        }

        _operators[strategy.Name] = strategy;
        return this;
    }

    public bool Contains(string operatorName) =>
        !string.IsNullOrWhiteSpace(operatorName) && _operators.ContainsKey(operatorName);

    public bool TryGet(string operatorName, out IOperatorStrategy? strategy)
    {
        if (string.IsNullOrWhiteSpace(operatorName))
        {
            strategy = null;
            return false;
        }

        return _operators.TryGetValue(operatorName, out strategy);
    }

    public IOperatorStrategy GetRequired(string operatorName)
    {
        if (TryGet(operatorName, out var strategy) && strategy is not null)
        {
            return strategy;
        }

        throw new KeyNotFoundException($"Unknown operator: '{operatorName}'.");
    }

    public static OperatorRegistry CreateDefault() =>
        new OperatorRegistry()
            .Register(new EqualsOperator())
            .Register(new NotEqualsOperator())
            .Register(new GreaterThanOperator())
            .Register(new GreaterThanOrEqualOperator())
            .Register(new LessThanOperator())
            .Register(new LessThanOrEqualOperator())
            .Register(new BetweenOperator())
            .Register(new InOperator())
            .Register(new ContainsOperator())
            .Register(new StartsWithOperator())
            .Register(new RegexOperator());
}
