using System.Text.Json;

namespace RuleEngine.Domain.Context;

/// <summary>
/// Ham JSON metnini veya JsonElement'i immutable bir nesne grafiğine çevirip güvenli dot-notation erişimi sunar.
/// </summary>
public sealed class JsonRuleContext : IRuleContext
{
    private readonly ObjectRuleContext _inner;

    private JsonRuleContext(IReadOnlyDictionary<string, object?> root)
    {
        _inner = new ObjectRuleContext(root);
    }

    public static JsonRuleContext FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("Context JSON cannot be null or empty.", nameof(json));
        }

        using var document = JsonDocument.Parse(json);
        return FromElement(document.RootElement);
    }

    public static JsonRuleContext FromElement(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Context JSON root must be a JSON object.", nameof(root));
        }

        var normalized = (IReadOnlyDictionary<string, object?>)NormalizeElement(root)!;
        return new JsonRuleContext(normalized);
    }

    public bool TryGetValue(string fieldPath, out object? value) =>
        _inner.TryGetValue(fieldPath, out value);

    private static object? NormalizeElement(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => NormalizeObject(element),
        JsonValueKind.Array => element.EnumerateArray().Select(NormalizeElement).ToArray(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetDecimal(out var dec) ? dec : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        _ => null
    };

    private static Dictionary<string, object?> NormalizeObject(JsonElement element)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in element.EnumerateObject())
        {
            dict[property.Name] = NormalizeElement(property.Value);
        }

        return dict;
    }
}
