namespace RuleEngine.Domain.Context;

public interface IRuleContext
{
    bool TryGetValue(string fieldPath, out object? value);
}
