using System.Text.Json;
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Rule;

namespace RuleEngine.Parser;

/// <summary>
/// Deklaratif JSON kural tanımını immutable RuleSet AST yapısına dönüştürür.
/// </summary>
public sealed class JsonRuleParser
{
    public RuleSet ParseAndValidate(string json, RuleSetValidator? validator = null)
    {
        var ruleSet = Parse(json);
        (validator ?? new RuleSetValidator()).ValidateAndThrow(ruleSet);
        return ruleSet;
    }

    public RuleSet Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new RuleParseException("Rule JSON cannot be null or empty.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new RuleParseException($"Invalid JSON syntax: {ex.Message}", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new RuleParseException("RuleSet root must be a JSON object.");
            }

            var version = GetOptionalString(root, "version") ?? "1.0";
            var conflictPolicy = ParseConflictPolicy(GetOptionalString(root, "conflictPolicy"));
            var effectiveFrom = GetOptionalDateTimeOffset(root, "effectiveFrom", "root");
            var effectiveTo = GetOptionalDateTimeOffset(root, "effectiveTo", "root");

            if (!root.TryGetProperty("rules", out var rulesElement) || rulesElement.ValueKind != JsonValueKind.Array)
            {
                throw new RuleParseException("RuleSet must contain a 'rules' array.");
            }

            var rules = new List<RuleDefinition>();
            var index = 0;
            foreach (var ruleElement in rulesElement.EnumerateArray())
            {
                rules.Add(ParseRule(ruleElement, index));
                index++;
            }

            return new RuleSet(version, conflictPolicy, rules, effectiveFrom, effectiveTo);
        }
    }

    private static RuleDefinition ParseRule(JsonElement element, int index)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new RuleParseException($"Rule at index {index} must be a JSON object.");
        }

        var id = GetRequiredString(element, "id", $"rules[{index}]");
        var name = GetRequiredString(element, "name", $"rules[{index}]");

        if (!element.TryGetProperty("priority", out var priorityElement) ||
            priorityElement.ValueKind != JsonValueKind.Number ||
            !priorityElement.TryGetInt32(out var priority))
        {
            throw new RuleParseException($"Rule '{id}' must define an integer 'priority'.");
        }

        if (!element.TryGetProperty("condition", out var conditionElement))
        {
            throw new RuleParseException($"Rule '{id}' must define a 'condition' object.");
        }

        if (!element.TryGetProperty("action", out var actionElement))
        {
            throw new RuleParseException($"Rule '{id}' must define an 'action' object.");
        }

        var condition = ParseCondition(conditionElement, $"rules[{index}].condition");
        var action = ParseAction(actionElement, id);
        var effectiveFrom = GetOptionalDateTimeOffset(element, "effectiveFrom", $"rules[{index}]");
        var effectiveTo = GetOptionalDateTimeOffset(element, "effectiveTo", $"rules[{index}]");

        return new RuleDefinition(id, name, priority, condition, action, effectiveFrom, effectiveTo);
    }

    private static ConditionNode ParseCondition(JsonElement element, string path)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new RuleParseException($"Condition at '{path}' must be a JSON object.");
        }

        var hasAll = element.TryGetProperty("all", out var allElement);
        var hasAny = element.TryGetProperty("any", out var anyElement);
        var hasNot = element.TryGetProperty("not", out var notElement);
        var hasField = element.TryGetProperty("field", out _);

        var matchedKinds = (hasAll ? 1 : 0) + (hasAny ? 1 : 0) + (hasNot ? 1 : 0) + (hasField ? 1 : 0);
        if (matchedKinds != 1)
        {
            throw new RuleParseException(
                $"Condition at '{path}' must specify exactly one of 'all', 'any', 'not', or a leaf ('field'/'operator'/'value').");
        }

        if (hasAll)
        {
            var children = ParseConditionArray(allElement, $"{path}.all");
            return new AllCondition(children);
        }

        if (hasAny)
        {
            var children = ParseConditionArray(anyElement, $"{path}.any");
            return new AnyCondition(children);
        }

        if (hasNot)
        {
            var inner = ParseCondition(notElement, $"{path}.not");
            return new NotCondition(inner);
        }

        var field = GetRequiredString(element, "field", path);
        var op = GetRequiredString(element, "operator", path);

        if (!element.TryGetProperty("value", out var valueElement))
        {
            throw new RuleParseException($"Leaf condition at '{path}' must define 'value'.");
        }

        var value = ExtractValue(valueElement, $"{path}.value");
        return new LeafCondition(field, op, value);
    }

    private static IReadOnlyList<ConditionNode> ParseConditionArray(JsonElement arrayElement, string path)
    {
        if (arrayElement.ValueKind != JsonValueKind.Array)
        {
            throw new RuleParseException($"'{path}' must be a JSON array.");
        }

        var children = new List<ConditionNode>();
        var idx = 0;
        foreach (var childElement in arrayElement.EnumerateArray())
        {
            children.Add(ParseCondition(childElement, $"{path}[{idx}]"));
            idx++;
        }

        return children;
    }

    private static RuleAction ParseAction(JsonElement element, string ruleId)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new RuleParseException($"Action for rule '{ruleId}' must be a JSON object.");
        }

        var decisionText = GetRequiredString(element, "decision", $"rule '{ruleId}'.action");
        var decision = ParseDecision(decisionText, ruleId);
        var reason = GetOptionalString(element, "reason") ?? string.Empty;
        var approverRole = GetOptionalString(element, "approverRole");

        return new RuleAction(decision, reason, approverRole);
    }

    private static RuleDecision ParseDecision(string value, string ruleId) =>
        value.Trim().ToUpperInvariant() switch
        {
            "ALLOW" => RuleDecision.Allow,
            "DENY" => RuleDecision.Deny,
            "REQUIRE_APPROVAL" => RuleDecision.RequireApproval,
            _ => throw new RuleParseException($"Unknown decision '{value}' in rule '{ruleId}'.")
        };

    private static ConflictPolicy ParseConflictPolicy(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ConflictPolicy.DenyOverrides;
        }

        return value.Trim().ToUpperInvariant() switch
        {
            "DENY_OVERRIDES" => ConflictPolicy.DenyOverrides,
            "FIRST_MATCH" => ConflictPolicy.FirstMatch,
            "HIGHEST_PRIORITY" => ConflictPolicy.HighestPriority,
            "COLLECT_ALL" => ConflictPolicy.CollectAll,
            _ => throw new RuleParseException($"Unknown conflictPolicy '{value}'.")
        };
    }

    private static object? ExtractValue(JsonElement element, string path) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetDecimal(out var dec) ? dec : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Array => element.EnumerateArray()
            .Select((item, i) => ExtractValue(item, $"{path}[{i}]"))
            .ToArray(),
        _ => throw new RuleParseException($"Unsupported value kind '{element.ValueKind}' at '{path}'.")
    };

    private static string GetRequiredString(JsonElement element, string propertyName, string path)
    {
        if (!element.TryGetProperty(propertyName, out var prop) ||
            prop.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(prop.GetString()))
        {
            throw new RuleParseException($"'{path}' must define a non-empty string '{propertyName}'.");
        }

        return prop.GetString()!;
    }

    private static string? GetOptionalString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind != JsonValueKind.String)
        {
            throw new RuleParseException($"Property '{propertyName}' must be a string.");
        }

        return prop.GetString();
    }

    private static DateTimeOffset? GetOptionalDateTimeOffset(JsonElement element, string propertyName, string path)
    {
        var raw = GetOptionalString(element, propertyName);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (!DateTimeOffset.TryParse(
                raw,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind,
                out var parsed))
        {
            throw new RuleParseException($"Property '{path}.{propertyName}' has invalid ISO-8601 date value '{raw}'.");
        }

        return parsed;
    }
}
