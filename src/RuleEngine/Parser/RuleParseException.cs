namespace RuleEngine.Parser;

public sealed class RuleParseException : Exception
{
    public RuleParseException(string message) : base(message)
    {
    }

    public RuleParseException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
