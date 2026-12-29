using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace RuleEngine.Domain.Context;

/// <summary>
/// POCO/record veya sözlük tabanlı nesnelerden güvenli ve büyük/küçük harf duyarsız alan okur.
/// </summary>
public sealed class ObjectRuleContext : IRuleContext
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyDictionary<string, PropertyInfo>> PropertyCache = new();
    private readonly object _source;

    public ObjectRuleContext(object source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public bool TryGetValue(string fieldPath, out object? value)
    {
        if (string.IsNullOrWhiteSpace(fieldPath))
        {
            value = null;
            return false;
        }

        object? current = _source;
        var segments = fieldPath.Split('.');

        foreach (var segment in segments)
        {
            if (string.IsNullOrWhiteSpace(segment) || current is null)
            {
                value = null;
                return false;
            }

            if (!TryReadSegment(current, segment, out current))
            {
                value = null;
                return false;
            }
        }

        value = current;
        return true;
    }

    private static bool TryReadSegment(object target, string segment, out object? value)
    {
        if (target is IReadOnlyDictionary<string, object?> readOnlyDict)
        {
            foreach (var kvp in readOnlyDict)
            {
                if (string.Equals(kvp.Key, segment, StringComparison.OrdinalIgnoreCase))
                {
                    value = kvp.Value;
                    return true;
                }
            }

            value = null;
            return false;
        }

        if (target is IDictionary dictionary)
        {
            foreach (DictionaryEntry entry in dictionary)
            {
                if (entry.Key is string key && string.Equals(key, segment, StringComparison.OrdinalIgnoreCase))
                {
                    value = entry.Value;
                    return true;
                }
            }

            value = null;
            return false;
        }

        var properties = PropertyCache.GetOrAdd(target.GetType(), static type =>
        {
            var map = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.CanRead && prop.GetIndexParameters().Length == 0 && !map.ContainsKey(prop.Name))
                {
                    map[prop.Name] = prop;
                }
            }

            return map;
        });

        if (!properties.TryGetValue(segment, out var property))
        {
            value = null;
            return false;
        }

        value = property.GetValue(target);
        return true;
    }
}
