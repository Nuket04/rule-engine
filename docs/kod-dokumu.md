# RuleEngine (.NET 8) — Tüm Kaynak Kodlar

Bu dosya projedeki tüm çözüm, çekirdek kütüphane, CLI, sentetik örnek ve test kodlarını tek bir Markdown belgesinde toplar.

---

## 1. Çözüm ve Proje Dosyaları

### `RuleEngine.sln`

```text
Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "RuleEngine", "src\RuleEngine\RuleEngine.csproj", "{1A2B3C4D-1111-4AAA-8BBB-111111111111}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "RuleEngine.Cli", "src\RuleEngine.Cli\RuleEngine.Cli.csproj", "{3C4D5E6F-3333-4CCC-ADDD-333333333333}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "RuleEngine.Tests", "tests\RuleEngine.Tests\RuleEngine.Tests.csproj", "{2B3C4D5E-2222-4BBB-9CCC-222222222222}"
EndProject
Global
	GlobalSection(SolutionConfigurationPlatforms) = preSolution
		Debug|Any CPU = Debug|Any CPU
		Release|Any CPU = Release|Any CPU
	EndGlobalSection
	GlobalSection(ProjectConfigurationPlatforms) = postSolution
		{1A2B3C4D-1111-4AAA-8BBB-111111111111}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{1A2B3C4D-1111-4AAA-8BBB-111111111111}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{1A2B3C4D-1111-4AAA-8BBB-111111111111}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{1A2B3C4D-1111-4AAA-8BBB-111111111111}.Release|Any CPU.Build.0 = Release|Any CPU
		{3C4D5E6F-3333-4CCC-ADDD-333333333333}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{3C4D5E6F-3333-4CCC-ADDD-333333333333}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{3C4D5E6F-3333-4CCC-ADDD-333333333333}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{3C4D5E6F-3333-4CCC-ADDD-333333333333}.Release|Any CPU.Build.0 = Release|Any CPU
		{2B3C4D5E-2222-4BBB-9CCC-222222222222}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{2B3C4D5E-2222-4BBB-9CCC-222222222222}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{2B3C4D5E-2222-4BBB-9CCC-222222222222}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{2B3C4D5E-2222-4BBB-9CCC-222222222222}.Release|Any CPU.Build.0 = Release|Any CPU
	EndGlobalSection
EndGlobal
```

### `src/RuleEngine/RuleEngine.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>

</Project>
```

### `src/RuleEngine.Cli/RuleEngine.Cli.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\RuleEngine\RuleEngine.csproj" />
  </ItemGroup>

</Project>
```

### `tests/RuleEngine.Tests/RuleEngine.Tests.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\RuleEngine\RuleEngine.csproj" />
    <ProjectReference Include="..\..\src\RuleEngine.Cli\RuleEngine.Cli.csproj" />
  </ItemGroup>

  <ItemGroup>
    <None Update="Fixtures\**\*.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
  </ItemGroup>

</Project>
```

---

## 2. Çekirdek Kütüphane (src/RuleEngine)

### `src/RuleEngine/Domain/Ast/ConditionNode.cs`

```csharp
namespace RuleEngine.Domain.Ast;

public abstract record ConditionNode;

public sealed record LeafCondition(
    string Field,
    string Operator,
    object? Value
) : ConditionNode;

public sealed record AllCondition(
    IReadOnlyList<ConditionNode> Children
) : ConditionNode;

public sealed record AnyCondition(
    IReadOnlyList<ConditionNode> Children
) : ConditionNode;

public sealed record NotCondition(
    ConditionNode Inner
) : ConditionNode;
```

### `src/RuleEngine/Domain/Context/ExpenseRequest.cs`

```csharp
namespace RuleEngine.Domain.Context;

/// <summary>
/// Sentetik masraf onay ve yetkilendirme bağlamı.
/// </summary>
public sealed record ExpenseRequest(
    string RequestId,
    decimal Amount,
    string Currency,
    string Department,
    string RequesterRole,
    bool IsWeekend,
    bool HasReceipt
);
```

### `src/RuleEngine/Domain/Context/IRuleContext.cs`

```csharp
namespace RuleEngine.Domain.Context;

public interface IRuleContext
{
    bool TryGetValue(string fieldPath, out object? value);
}
```

### `src/RuleEngine/Domain/Context/JsonRuleContext.cs`

```csharp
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
```

### `src/RuleEngine/Domain/Context/ObjectRuleContext.cs`

```csharp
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
```

### `src/RuleEngine/Domain/Result/EvaluationResult.cs`

```csharp
using RuleEngine.Domain.Rule;

namespace RuleEngine.Domain.Result;

/// <summary>
/// Kural motorunun nihai kararı ve denetim (audit) amaçlı açıklanabilir izi.
/// </summary>
public sealed record EvaluationResult(
    RuleDecision Decision,
    IReadOnlyList<string> ApproverRoles,
    IReadOnlyList<string> MatchedRuleIds,
    IReadOnlyList<string> Reasons,
    bool DefaultApplied,
    IReadOnlyList<RuleTrace> Trace,
    string? RuleSetVersion = null
)
{
    public static EvaluationResult DefaultDeny(
        IReadOnlyList<RuleTrace> trace,
        string reason = "No rules matched; default-deny policy applied.",
        string? ruleSetVersion = null) =>
        new(
            Decision: RuleDecision.Deny,
            ApproverRoles: Array.Empty<string>(),
            MatchedRuleIds: Array.Empty<string>(),
            Reasons: new[] { reason },
            DefaultApplied: true,
            Trace: trace,
            RuleSetVersion: ruleSetVersion
        );
}
```

### `src/RuleEngine/Domain/Result/TraceModels.cs`

```csharp
namespace RuleEngine.Domain.Result;

public sealed record NodeTrace(
    string NodeType,
    bool Matched,
    string Summary,
    string? FailureReason = null,
    IReadOnlyList<NodeTrace>? Children = null
);

public sealed record RuleTrace(
    string RuleId,
    string RuleName,
    bool Matched,
    string Details,
    NodeTrace RootNode
);
```

### `src/RuleEngine/Domain/Rule/RuleModels.cs`

```csharp
namespace RuleEngine.Domain.Rule;

public enum RuleDecision
{
    Allow,
    Deny,
    RequireApproval
}

public enum ConflictPolicy
{
    DenyOverrides,
    FirstMatch,
    HighestPriority,
    CollectAll
}

public sealed record RuleAction(
    RuleDecision Decision,
    string Reason,
    string? ApproverRole = null
);

public sealed record RuleDefinition(
    string Id,
    string Name,
    int Priority,
    Ast.ConditionNode Condition,
    RuleAction Action,
    DateTimeOffset? EffectiveFrom = null,
    DateTimeOffset? EffectiveTo = null
)
{
    public bool IsEffectiveAt(DateTimeOffset timestamp)
    {
        if (EffectiveFrom.HasValue && timestamp < EffectiveFrom.Value)
        {
            return false;
        }

        if (EffectiveTo.HasValue && timestamp > EffectiveTo.Value)
        {
            return false;
        }

        return true;
    }
}

public sealed record RuleSet(
    string Version,
    ConflictPolicy ConflictPolicy,
    IReadOnlyList<RuleDefinition> Rules,
    DateTimeOffset? EffectiveFrom = null,
    DateTimeOffset? EffectiveTo = null
)
{
    public bool IsEffectiveAt(DateTimeOffset timestamp)
    {
        if (EffectiveFrom.HasValue && timestamp < EffectiveFrom.Value)
        {
            return false;
        }

        if (EffectiveTo.HasValue && timestamp > EffectiveTo.Value)
        {
            return false;
        }

        return true;
    }
}
```

### `src/RuleEngine/Domain/Time/IClock.cs`

```csharp
namespace RuleEngine.Domain.Time;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public static SystemClock Instance { get; } = new();

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed class FixedClock : IClock
{
    public FixedClock(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; set; }
}
```

### `src/RuleEngine/Engine/CompiledRuleSet.cs`

```csharp
using RuleEngine.Domain.Rule;
using RuleEngine.Pipeline;

namespace RuleEngine.Engine;

/// <summary>
/// Başlangıçta bir kez doğrulanıp öncelik/politika sırasına dizilmiş, tekrar kullanılabilir immutable kural seti.
/// </summary>
public sealed class CompiledRuleSet
{
    public CompiledRuleSet(RuleSet ruleSet)
    {
        RuleSet = ruleSet ?? throw new ArgumentNullException(nameof(ruleSet));
        Strategy = ConflictResolutionStrategies.Get(ruleSet.ConflictPolicy);
        OrderedRules = Strategy.OrderRules(ruleSet.Rules);
    }

    public RuleSet RuleSet { get; }

    public IConflictResolutionStrategy Strategy { get; }

    public IReadOnlyList<RuleDefinition> OrderedRules { get; }
}
```

### `src/RuleEngine/Engine/RuleEvaluator.cs`

```csharp
using System.Collections;
using System.Globalization;
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;
using RuleEngine.Domain.Time;
using RuleEngine.Operators;

namespace RuleEngine.Engine;

/// <summary>
/// Kural ağacını (Composite AST) yan etkisiz olarak değerlendirir ve açıklanabilir iz (trace) üretir.
/// </summary>
public sealed class RuleEvaluator
{
    private readonly OperatorRegistry _registry;
    private readonly IClock _clock;

    public RuleEvaluator(OperatorRegistry? registry = null, IClock? clock = null)
    {
        _registry = registry ?? OperatorRegistry.CreateDefault();
        _clock = clock ?? SystemClock.Instance;
    }

    public NodeTrace EvaluateNode(ConditionNode node, IRuleContext context)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(context);

        return node switch
        {
            LeafCondition leaf => EvaluateLeaf(leaf, context),
            AllCondition all => EvaluateAll(all, context),
            AnyCondition any => EvaluateAny(any, context),
            NotCondition not => EvaluateNot(not, context),
            _ => throw new NotSupportedException($"Unsupported condition node type: {node.GetType().Name}")
        };
    }

    public RuleTrace EvaluateRule(RuleDefinition rule, IRuleContext context, DateTimeOffset? evaluatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(context);

        var timestamp = evaluatedAt ?? _clock.UtcNow;
        if (!rule.IsEffectiveAt(timestamp))
        {
            var inactiveNode = new NodeTrace(
                NodeType: "rule",
                Matched: false,
                Summary: "SKIPPED (INACTIVE_RULE)",
                FailureReason: "INACTIVE_RULE");

            return new RuleTrace(
                RuleId: rule.Id,
                RuleName: rule.Name,
                Matched: false,
                Details: inactiveNode.Summary,
                RootNode: inactiveNode);
        }

        var rootTrace = EvaluateNode(rule.Condition, context);
        return new RuleTrace(
            RuleId: rule.Id,
            RuleName: rule.Name,
            Matched: rootTrace.Matched,
            Details: rootTrace.Summary,
            RootNode: rootTrace
        );
    }

    public IReadOnlyList<RuleTrace> EvaluateRules(RuleSet ruleSet, IRuleContext context, DateTimeOffset? evaluatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(ruleSet);
        ArgumentNullException.ThrowIfNull(context);

        var timestamp = evaluatedAt ?? _clock.UtcNow;
        var traces = new List<RuleTrace>(ruleSet.Rules.Count);
        foreach (var rule in ruleSet.Rules)
        {
            traces.Add(EvaluateRule(rule, context, timestamp));
        }

        return traces;
    }

    private NodeTrace EvaluateLeaf(LeafCondition leaf, IRuleContext context)
    {
        var expectedFormatted = FormatValue(leaf.Value);

        if (!context.TryGetValue(leaf.Field, out var actualValue))
        {
            return new NodeTrace(
                NodeType: "leaf",
                Matched: false,
                Summary: $"{leaf.Field}(<missing>) {leaf.Operator} {expectedFormatted}: FAIL (FIELD_MISSING)",
                FailureReason: "FIELD_MISSING"
            );
        }

        var actualFormatted = FormatValue(actualValue);

        if (!_registry.TryGet(leaf.Operator, out var strategy) || strategy is null)
        {
            return new NodeTrace(
                NodeType: "leaf",
                Matched: false,
                Summary: $"{leaf.Field}({actualFormatted}) {leaf.Operator} {expectedFormatted}: FAIL (UNKNOWN_OPERATOR)",
                FailureReason: "UNKNOWN_OPERATOR"
            );
        }

        var result = strategy.Evaluate(actualValue, leaf.Value);
        var status = result.IsMatch
            ? "PASS"
            : string.IsNullOrEmpty(result.FailureReason)
                ? "FAIL"
                : $"FAIL ({result.FailureReason})";

        return new NodeTrace(
            NodeType: "leaf",
            Matched: result.IsMatch,
            Summary: $"{leaf.Field}({actualFormatted}) {leaf.Operator} {expectedFormatted}: {status}",
            FailureReason: result.FailureReason
        );
    }

    private NodeTrace EvaluateAll(AllCondition all, IRuleContext context)
    {
        if (all.Children.Count == 0)
        {
            return new NodeTrace(
                NodeType: "all",
                Matched: false,
                Summary: "all -> []: FAIL (EMPTY_COMPOSITE)",
                FailureReason: "EMPTY_COMPOSITE",
                Children: Array.Empty<NodeTrace>()
            );
        }

        var childTraces = new List<NodeTrace>(all.Children.Count);
        var allMatched = true;

        foreach (var child in all.Children)
        {
            var childTrace = EvaluateNode(child, context);
            childTraces.Add(childTrace);
            if (!childTrace.Matched)
            {
                allMatched = false;
            }
        }

        var summary = $"all -> [{string.Join(", ", childTraces.Select(c => c.Summary))}]";
        return new NodeTrace(
            NodeType: "all",
            Matched: allMatched,
            Summary: summary,
            Children: childTraces
        );
    }

    private NodeTrace EvaluateAny(AnyCondition any, IRuleContext context)
    {
        if (any.Children.Count == 0)
        {
            return new NodeTrace(
                NodeType: "any",
                Matched: false,
                Summary: "any -> []: FAIL (EMPTY_COMPOSITE)",
                FailureReason: "EMPTY_COMPOSITE",
                Children: Array.Empty<NodeTrace>()
            );
        }

        var childTraces = new List<NodeTrace>(any.Children.Count);
        var anyMatched = false;

        foreach (var child in any.Children)
        {
            var childTrace = EvaluateNode(child, context);
            childTraces.Add(childTrace);
            if (childTrace.Matched)
            {
                anyMatched = true;
            }
        }

        var summary = $"any -> [{string.Join(", ", childTraces.Select(c => c.Summary))}]";
        return new NodeTrace(
            NodeType: "any",
            Matched: anyMatched,
            Summary: summary,
            Children: childTraces
        );
    }

    private NodeTrace EvaluateNot(NotCondition not, IRuleContext context)
    {
        var innerTrace = EvaluateNode(not.Inner, context);
        var matched = !innerTrace.Matched;
        var summary = $"not({innerTrace.Summary}): {(matched ? "PASS" : "FAIL")}";

        return new NodeTrace(
            NodeType: "not",
            Matched: matched,
            Summary: summary,
            Children: new[] { innerTrace }
        );
    }

    private static string FormatValue(object? value) => value switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        string s => s,
        IEnumerable sequence => $"[{string.Join(",", sequence.Cast<object?>().Select(FormatValue))}]",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };
}
```

### `src/RuleEngine/Engine/RuleSetCache.cs`

```csharp
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using RuleEngine.Parser;

namespace RuleEngine.Engine;

/// <summary>
/// JSON kural tanımlarını bir kez parse+validate edip CompiledRuleSet olarak bellekte önbellekler.
/// </summary>
public sealed class RuleSetCache
{
    private readonly ConcurrentDictionary<string, CompiledRuleSet> _cache = new(StringComparer.Ordinal);
    private readonly JsonRuleParser _parser;
    private readonly RuleSetValidator _validator;
    private long _hits;
    private long _misses;

    public RuleSetCache(JsonRuleParser? parser = null, RuleSetValidator? validator = null)
    {
        _parser = parser ?? new JsonRuleParser();
        _validator = validator ?? new RuleSetValidator();
    }

    public int Count => _cache.Count;

    public long CacheHits => Interlocked.Read(ref _hits);

    public long CacheMisses => Interlocked.Read(ref _misses);

    public CompiledRuleSet GetOrAdd(string cacheKey, string json)
    {
        if (string.IsNullOrWhiteSpace(cacheKey))
        {
            throw new ArgumentException("Cache key cannot be null or whitespace.", nameof(cacheKey));
        }

        if (_cache.TryGetValue(cacheKey, out var existing))
        {
            Interlocked.Increment(ref _hits);
            return existing;
        }

        var compiled = Compile(json);
        if (_cache.TryAdd(cacheKey, compiled))
        {
            Interlocked.Increment(ref _misses);
            return compiled;
        }

        Interlocked.Increment(ref _hits);
        return _cache[cacheKey];
    }

    public CompiledRuleSet GetOrAddByContentHash(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new RuleParseException("Rule JSON cannot be null or empty.");
        }

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        var contentHash = Convert.ToHexString(hashBytes);
        return GetOrAdd(contentHash, json);
    }

    public bool TryGet(string cacheKey, out CompiledRuleSet? compiled) =>
        _cache.TryGetValue(cacheKey, out compiled);

    public bool Invalidate(string cacheKey) => _cache.TryRemove(cacheKey, out _);

    public void Clear() => _cache.Clear();

    private CompiledRuleSet Compile(string json)
    {
        var ruleSet = _parser.ParseAndValidate(json, _validator);
        return new CompiledRuleSet(ruleSet);
    }
}
```

### `src/RuleEngine/Operators/BuiltIns/ComparisonOperators.cs`

```csharp
using System.Collections;

namespace RuleEngine.Operators.BuiltIns;

public sealed class NotEqualsOperator : IOperatorStrategy
{
    public string Name => "neq";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        var isEqual = NumericTypeHelper.AreStrictlyEqual(actualValue, expectedValue, out var typeMismatch);

        if (typeMismatch)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return !isEqual ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class GreaterThanOrEqualOperator : IOperatorStrategy
{
    public string Name => "gte";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expected))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual >= expected ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class LessThanOperator : IOperatorStrategy
{
    public string Name => "lt";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expected))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual < expected ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class LessThanOrEqualOperator : IOperatorStrategy
{
    public string Name => "lte";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expected))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual <= expected ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}

public sealed class BetweenOperator : IOperatorStrategy
{
    public string Name => "between";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actual))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        if (expectedValue is null || expectedValue is string || expectedValue is not IEnumerable range)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        var bounds = range.Cast<object?>().ToArray();
        if (bounds.Length != 2 ||
            !NumericTypeHelper.TryToDecimal(bounds[0], out var min) ||
            !NumericTypeHelper.TryToDecimal(bounds[1], out var max))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        if (min > max)
        {
            return OperatorResult.Fail("INVALID_RANGE");
        }

        return actual >= min && actual <= max ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}
```

### `src/RuleEngine/Operators/BuiltIns/EqualsOperator.cs`

```csharp
namespace RuleEngine.Operators.BuiltIns;

public sealed class EqualsOperator : IOperatorStrategy
{
    public string Name => "eq";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        var isEqual = NumericTypeHelper.AreStrictlyEqual(actualValue, expectedValue, out var typeMismatch);

        if (typeMismatch)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return isEqual ? OperatorResult.Pass() : OperatorResult.Fail();
    }
}
```

### `src/RuleEngine/Operators/BuiltIns/GreaterThanOperator.cs`

```csharp
namespace RuleEngine.Operators.BuiltIns;

public sealed class GreaterThanOperator : IOperatorStrategy
{
    public string Name => "gt";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (!NumericTypeHelper.TryToDecimal(actualValue, out var actualNumber) ||
            !NumericTypeHelper.TryToDecimal(expectedValue, out var expectedNumber))
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actualNumber > expectedNumber
            ? OperatorResult.Pass()
            : OperatorResult.Fail();
    }
}
```

### `src/RuleEngine/Operators/BuiltIns/InOperator.cs`

```csharp
using System.Collections;

namespace RuleEngine.Operators.BuiltIns;

public sealed class InOperator : IOperatorStrategy
{
    public string Name => "in";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (expectedValue is null || expectedValue is string || expectedValue is not IEnumerable candidates)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        foreach (var candidate in candidates)
        {
            if (NumericTypeHelper.AreStrictlyEqual(actualValue, candidate, out _))
            {
                return OperatorResult.Pass();
            }
        }

        return OperatorResult.Fail();
    }
}
```

### `src/RuleEngine/Operators/BuiltIns/NumericTypeHelper.cs`

```csharp
namespace RuleEngine.Operators.BuiltIns;

internal static class NumericTypeHelper
{
    public static bool TryToDecimal(object? value, out decimal result)
    {
        switch (value)
        {
            case byte b:
                result = b;
                return true;
            case sbyte sb:
                result = sb;
                return true;
            case short s:
                result = s;
                return true;
            case ushort us:
                result = us;
                return true;
            case int i:
                result = i;
                return true;
            case uint ui:
                result = ui;
                return true;
            case long l:
                result = l;
                return true;
            case ulong ul:
                result = ul;
                return true;
            case decimal d:
                result = d;
                return true;
            case float f when !float.IsNaN(f) && !float.IsInfinity(f):
                try
                {
                    result = Convert.ToDecimal(f);
                    return true;
                }
                catch (OverflowException)
                {
                    result = default;
                    return false;
                }
            case double dbl when !double.IsNaN(dbl) && !double.IsInfinity(dbl):
                try
                {
                    result = Convert.ToDecimal(dbl);
                    return true;
                }
                catch (OverflowException)
                {
                    result = default;
                    return false;
                }
            default:
                result = default;
                return false;
        }
    }

    public static bool AreStrictlyEqual(object? left, object? right, out bool typeMismatch)
    {
        typeMismatch = false;

        if (left is null && right is null)
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        var leftIsNumeric = TryToDecimal(left, out var leftNumber);
        var rightIsNumeric = TryToDecimal(right, out var rightNumber);

        if (leftIsNumeric && rightIsNumeric)
        {
            return leftNumber == rightNumber;
        }

        if (leftIsNumeric != rightIsNumeric || left.GetType() != right.GetType())
        {
            typeMismatch = true;
            return false;
        }

        return Equals(left, right);
    }
}
```

### `src/RuleEngine/Operators/BuiltIns/StringAndRegexOperators.cs`

```csharp
using System.Collections;
using System.Text.RegularExpressions;

namespace RuleEngine.Operators.BuiltIns;

public sealed class ContainsOperator : IOperatorStrategy
{
    public string Name => "contains";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is string actualString)
        {
            if (expectedValue is not string substring)
            {
                return OperatorResult.Fail("TYPE_MISMATCH");
            }

            return actualString.Contains(substring, StringComparison.Ordinal)
                ? OperatorResult.Pass()
                : OperatorResult.Fail();
        }

        if (actualValue is IEnumerable sequence)
        {
            foreach (var item in sequence)
            {
                if (NumericTypeHelper.AreStrictlyEqual(item, expectedValue, out _))
                {
                    return OperatorResult.Pass();
                }
            }

            return OperatorResult.Fail();
        }

        return OperatorResult.Fail("TYPE_MISMATCH");
    }
}

public sealed class StartsWithOperator : IOperatorStrategy
{
    public string Name => "startsWith";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is not string actualString || expectedValue is not string prefix)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actualString.StartsWith(prefix, StringComparison.Ordinal)
            ? OperatorResult.Pass()
            : OperatorResult.Fail();
    }
}

/// <summary>
/// ReDoS (catastrophic backtracking) saldırılarına karşı kısa zaman aşımı korumalı regex operatörü.
/// </summary>
public sealed class RegexOperator : IOperatorStrategy
{
    private readonly TimeSpan _timeout;

    public RegexOperator(TimeSpan? timeout = null)
    {
        var effectiveTimeout = timeout ?? TimeSpan.FromMilliseconds(100);
        if (effectiveTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), "Regex timeout must be positive.");
        }

        _timeout = effectiveTimeout;
    }

    public string Name => "regex";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is not string input || expectedValue is not string pattern)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        try
        {
            var matched = Regex.IsMatch(input, pattern, RegexOptions.CultureInvariant, _timeout);
            return matched ? OperatorResult.Pass() : OperatorResult.Fail();
        }
        catch (RegexMatchTimeoutException)
        {
            return OperatorResult.Fail("REGEX_TIMEOUT");
        }
        catch (ArgumentException)
        {
            return OperatorResult.Fail("INVALID_REGEX");
        }
    }
}
```

### `src/RuleEngine/Operators/IOperatorStrategy.cs`

```csharp
namespace RuleEngine.Operators;

public interface IOperatorStrategy
{
    string Name { get; }

    OperatorResult Evaluate(object? actualValue, object? expectedValue);
}
```

### `src/RuleEngine/Operators/OperatorRegistry.cs`

```csharp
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
```

### `src/RuleEngine/Operators/OperatorResult.cs`

```csharp
namespace RuleEngine.Operators;

public sealed record OperatorResult(bool IsMatch, string? FailureReason = null)
{
    public static OperatorResult Pass() => new(true);

    public static OperatorResult Fail(string? reason = null) => new(false, reason);
}
```

### `src/RuleEngine/Parser/JsonRuleParser.cs`

```csharp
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
```

### `src/RuleEngine/Parser/RuleParseException.cs`

```csharp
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
```

### `src/RuleEngine/Parser/RuleSetValidator.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Rule;
using RuleEngine.Operators;

namespace RuleEngine.Parser;

/// <summary>
/// Kural setlerini yükleme anında (load-time) güvenlik ve tutarlılık sınırlarına karşı doğrular.
/// </summary>
public sealed class RuleSetValidator
{
    private readonly OperatorRegistry _registry;
    private readonly RuleValidationOptions _options;

    public RuleSetValidator(OperatorRegistry? registry = null, RuleValidationOptions? options = null)
    {
        _registry = registry ?? OperatorRegistry.CreateDefault();
        _options = options ?? new RuleValidationOptions();

        if (_options.MaxDepth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxDepth must be at least 1.");
        }

        if (_options.MaxNodesPerRule < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxNodesPerRule must be at least 1.");
        }
    }

    public IReadOnlyList<RuleValidationError> Validate(RuleSet ruleSet)
    {
        ArgumentNullException.ThrowIfNull(ruleSet);

        var errors = new List<RuleValidationError>();
        var seenRuleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (ruleSet.EffectiveFrom.HasValue &&
            ruleSet.EffectiveTo.HasValue &&
            ruleSet.EffectiveFrom.Value > ruleSet.EffectiveTo.Value)
        {
            errors.Add(new RuleValidationError(
                Code: "INVALID_EFFECTIVE_WINDOW",
                Path: "effectiveFrom",
                Message: "RuleSet 'effectiveFrom' cannot be later than 'effectiveTo'."));
        }

        for (var i = 0; i < ruleSet.Rules.Count; i++)
        {
            var rule = ruleSet.Rules[i];
            var rulePath = $"rules[{i}]";

            if (_options.RejectDuplicateRuleIds && !seenRuleIds.Add(rule.Id))
            {
                errors.Add(new RuleValidationError(
                    Code: "DUPLICATE_RULE_ID",
                    Path: $"{rulePath}.id",
                    Message: $"Duplicate rule id '{rule.Id}'."));
            }

            if (rule.Action.Decision == RuleDecision.RequireApproval &&
                string.IsNullOrWhiteSpace(rule.Action.ApproverRole))
            {
                errors.Add(new RuleValidationError(
                    Code: "MISSING_APPROVER_ROLE",
                    Path: $"{rulePath}.action.approverRole",
                    Message: $"Rule '{rule.Id}' requires approval but does not specify 'approverRole'."));
            }

            if (rule.EffectiveFrom.HasValue &&
                rule.EffectiveTo.HasValue &&
                rule.EffectiveFrom.Value > rule.EffectiveTo.Value)
            {
                errors.Add(new RuleValidationError(
                    Code: "INVALID_EFFECTIVE_WINDOW",
                    Path: $"{rulePath}.effectiveFrom",
                    Message: $"Rule '{rule.Id}' has 'effectiveFrom' later than 'effectiveTo'."));
            }

            var state = new TraversalState();
            ValidateNode(rule.Condition, $"{rulePath}.condition", depth: 1, state, errors);
        }

        return errors;
    }

    public void ValidateAndThrow(RuleSet ruleSet)
    {
        var errors = Validate(ruleSet);
        if (errors.Count > 0)
        {
            throw new RuleValidationException(errors);
        }
    }

    private void ValidateNode(
        ConditionNode node,
        string path,
        int depth,
        TraversalState state,
        List<RuleValidationError> errors)
    {
        state.NodeCount++;
        if (state.NodeCount > _options.MaxNodesPerRule)
        {
            if (!state.MaxNodesReported)
            {
                state.MaxNodesReported = true;
                errors.Add(new RuleValidationError(
                    Code: "MAX_NODES_EXCEEDED",
                    Path: path,
                    Message: $"Rule condition exceeds maximum allowed node count ({_options.MaxNodesPerRule})."));
            }

            return;
        }

        if (depth > _options.MaxDepth)
        {
            errors.Add(new RuleValidationError(
                Code: "MAX_DEPTH_EXCEEDED",
                Path: path,
                Message: $"Condition nesting depth ({depth}) exceeds maximum allowed depth ({_options.MaxDepth})."));
            return;
        }

        switch (node)
        {
            case LeafCondition leaf:
                if (string.IsNullOrWhiteSpace(leaf.Field))
                {
                    errors.Add(new RuleValidationError(
                        Code: "EMPTY_FIELD",
                        Path: $"{path}.field",
                        Message: "Leaf condition must define a non-empty 'field'."));
                }

                if (!_registry.Contains(leaf.Operator))
                {
                    errors.Add(new RuleValidationError(
                        Code: "UNKNOWN_OPERATOR",
                        Path: $"{path}.operator",
                        Message: $"Operator '{leaf.Operator}' is not registered."));
                }

                break;

            case AllCondition all:
                if (_options.RejectEmptyComposite && all.Children.Count == 0)
                {
                    errors.Add(new RuleValidationError(
                        Code: "EMPTY_COMPOSITE",
                        Path: $"{path}.all",
                        Message: "'all' condition block cannot be empty."));
                    return;
                }

                for (var i = 0; i < all.Children.Count; i++)
                {
                    ValidateNode(all.Children[i], $"{path}.all[{i}]", depth + 1, state, errors);
                }

                break;

            case AnyCondition any:
                if (_options.RejectEmptyComposite && any.Children.Count == 0)
                {
                    errors.Add(new RuleValidationError(
                        Code: "EMPTY_COMPOSITE",
                        Path: $"{path}.any",
                        Message: "'any' condition block cannot be empty."));
                    return;
                }

                for (var i = 0; i < any.Children.Count; i++)
                {
                    ValidateNode(any.Children[i], $"{path}.any[{i}]", depth + 1, state, errors);
                }

                break;

            case NotCondition not:
                ValidateNode(not.Inner, $"{path}.not", depth + 1, state, errors);
                break;

            default:
                errors.Add(new RuleValidationError(
                    Code: "UNSUPPORTED_NODE",
                    Path: path,
                    Message: $"Unsupported condition node type '{node.GetType().Name}'."));
                break;
        }
    }

    private sealed class TraversalState
    {
        public int NodeCount { get; set; }
        public bool MaxNodesReported { get; set; }
    }
}
```

### `src/RuleEngine/Parser/RuleValidationModels.cs`

```csharp
namespace RuleEngine.Parser;

public sealed record RuleValidationOptions(
    int MaxDepth = 10,
    int MaxNodesPerRule = 100,
    bool RejectEmptyComposite = true,
    bool RejectDuplicateRuleIds = true
);

public sealed record RuleValidationError(
    string Code,
    string Path,
    string Message
);

public sealed class RuleValidationException : Exception
{
    public RuleValidationException(IReadOnlyList<RuleValidationError> errors)
        : base(BuildMessage(errors))
    {
        Errors = errors ?? throw new ArgumentNullException(nameof(errors));
    }

    public IReadOnlyList<RuleValidationError> Errors { get; }

    private static string BuildMessage(IReadOnlyList<RuleValidationError> errors)
    {
        if (errors is null || errors.Count == 0)
        {
            return "RuleSet validation failed.";
        }

        var details = string.Join("; ", errors.Select(e => $"[{e.Code}] {e.Path}: {e.Message}"));
        return $"RuleSet validation failed with {errors.Count} error(s): {details}";
    }
}
```

### `src/RuleEngine/Pipeline/ApprovalHandlers.cs`

```csharp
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
```

### `src/RuleEngine/Pipeline/ApprovalPipeline.cs`

```csharp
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
```

### `src/RuleEngine/Pipeline/ConflictResolutionStrategies.cs`

```csharp
using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;

namespace RuleEngine.Pipeline;

public interface IConflictResolutionStrategy
{
    ConflictPolicy Policy { get; }

    IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules);

    bool ShouldShortCircuit(RuleDefinition matchedRule);

    EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces);
}

public static class ConflictResolutionStrategies
{
    private static readonly IReadOnlyDictionary<ConflictPolicy, IConflictResolutionStrategy> Strategies =
        new Dictionary<ConflictPolicy, IConflictResolutionStrategy>
        {
            [ConflictPolicy.DenyOverrides] = new DenyOverridesStrategy(),
            [ConflictPolicy.FirstMatch] = new FirstMatchStrategy(),
            [ConflictPolicy.HighestPriority] = new HighestPriorityStrategy(),
            [ConflictPolicy.CollectAll] = new CollectAllStrategy()
        };

    public static IConflictResolutionStrategy Get(ConflictPolicy policy)
    {
        if (Strategies.TryGetValue(policy, out var strategy))
        {
            return strategy;
        }

        throw new NotSupportedException($"Unsupported conflict policy: {policy}");
    }
}

/// <summary>
/// Öncelik sırasıyla değerlendirir; herhangi bir DENY kuralı eşleşirse kısa devre yapar ve tüm diğer kararları ezer.
/// </summary>
public sealed class DenyOverridesStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.DenyOverrides;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.OrderByDescending(r => r.Priority).ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) =>
        matchedRule.Action.Decision == RuleDecision.Deny;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var denyRules = matchedRules.Where(r => r.Action.Decision == RuleDecision.Deny).ToArray();
        if (denyRules.Length > 0)
        {
            return new EvaluationResult(
                Decision: RuleDecision.Deny,
                ApproverRoles: Array.Empty<string>(),
                MatchedRuleIds: denyRules.Select(r => r.Id).ToArray(),
                Reasons: CollectReasons(denyRules),
                DefaultApplied: false,
                Trace: traces);
        }

        var approvalRules = matchedRules.Where(r => r.Action.Decision == RuleDecision.RequireApproval).ToArray();
        if (approvalRules.Length > 0)
        {
            return new EvaluationResult(
                Decision: RuleDecision.RequireApproval,
                ApproverRoles: CollectApproverRoles(approvalRules),
                MatchedRuleIds: matchedRules.Select(r => r.Id).ToArray(),
                Reasons: CollectReasons(matchedRules),
                DefaultApplied: false,
                Trace: traces);
        }

        return new EvaluationResult(
            Decision: RuleDecision.Allow,
            ApproverRoles: Array.Empty<string>(),
            MatchedRuleIds: matchedRules.Select(r => r.Id).ToArray(),
            Reasons: CollectReasons(matchedRules),
            DefaultApplied: false,
            Trace: traces);
    }

    internal static string[] CollectReasons(IEnumerable<RuleDefinition> rules) =>
        rules.Select(r => r.Action.Reason)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .ToArray();

    internal static string[] CollectApproverRoles(IEnumerable<RuleDefinition> rules) =>
        rules.Select(r => r.Action.ApproverRole)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

/// <summary>
/// Kuralları tanımlandıkları sırayla değerlendirir; ilk eşleşen kuralın kararını uygular ve kısa devre yapar.
/// </summary>
public sealed class FirstMatchStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.FirstMatch;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) => true;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var winner = matchedRules[0];
        return SingleRuleResult(winner, traces);
    }

    internal static EvaluationResult SingleRuleResult(RuleDefinition winner, IReadOnlyList<RuleTrace> traces) =>
        new(
            Decision: winner.Action.Decision,
            ApproverRoles: winner.Action.Decision == RuleDecision.RequireApproval &&
                           !string.IsNullOrWhiteSpace(winner.Action.ApproverRole)
                ? new[] { winner.Action.ApproverRole! }
                : Array.Empty<string>(),
            MatchedRuleIds: new[] { winner.Id },
            Reasons: string.IsNullOrWhiteSpace(winner.Action.Reason)
                ? Array.Empty<string>()
                : new[] { winner.Action.Reason },
            DefaultApplied: false,
            Trace: traces);
}

/// <summary>
/// Kuralları azalan öncelik sırasıyla değerlendirir; en yüksek öncelikli ilk eşleşen kuralın kararını uygular.
/// </summary>
public sealed class HighestPriorityStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.HighestPriority;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.OrderByDescending(r => r.Priority).ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) => true;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var winner = matchedRules[0];
        return FirstMatchStrategy.SingleRuleResult(winner, traces);
    }
}

/// <summary>
/// Kısa devre yapmadan tüm kuralları değerlendirir; eşleşen tüm kural ID'lerini, gerekçeleri ve onay rollerini toplar.
/// Nihai karar önceliği güvenli tarafta kalacak şekilde DENY > REQUIRE_APPROVAL > ALLOW olarak belirlenir.
/// </summary>
public sealed class CollectAllStrategy : IConflictResolutionStrategy
{
    public ConflictPolicy Policy => ConflictPolicy.CollectAll;

    public IReadOnlyList<RuleDefinition> OrderRules(IReadOnlyList<RuleDefinition> rules) =>
        rules.OrderByDescending(r => r.Priority).ToArray();

    public bool ShouldShortCircuit(RuleDefinition matchedRule) => false;

    public EvaluationResult Resolve(IReadOnlyList<RuleDefinition> matchedRules, IReadOnlyList<RuleTrace> traces)
    {
        if (matchedRules.Count == 0)
        {
            return EvaluationResult.DefaultDeny(traces);
        }

        var decision = matchedRules.Any(r => r.Action.Decision == RuleDecision.Deny)
            ? RuleDecision.Deny
            : matchedRules.Any(r => r.Action.Decision == RuleDecision.RequireApproval)
                ? RuleDecision.RequireApproval
                : RuleDecision.Allow;

        return new EvaluationResult(
            Decision: decision,
            ApproverRoles: DenyOverridesStrategy.CollectApproverRoles(matchedRules),
            MatchedRuleIds: matchedRules.Select(r => r.Id).ToArray(),
            Reasons: DenyOverridesStrategy.CollectReasons(matchedRules),
            DefaultApplied: false,
            Trace: traces);
    }
}
```

### `src/RuleEngine/Pipeline/IApprovalHandler.cs`

```csharp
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
```

### `src/RuleEngine/Pipeline/PipelineContext.cs`

```csharp
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;
using RuleEngine.Domain.Rule;

namespace RuleEngine.Pipeline;

public sealed class PipelineContext
{
    public PipelineContext(
        RuleSet ruleSet,
        IRuleContext evaluationContext,
        IConflictResolutionStrategy strategy,
        DateTimeOffset evaluatedAt,
        IReadOnlyList<RuleDefinition>? preOrderedRules = null)
    {
        RuleSet = ruleSet ?? throw new ArgumentNullException(nameof(ruleSet));
        EvaluationContext = evaluationContext ?? throw new ArgumentNullException(nameof(evaluationContext));
        Strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        EvaluatedAt = evaluatedAt;
        OrderedRules = preOrderedRules ?? strategy.OrderRules(ruleSet.Rules);
    }

    public RuleSet RuleSet { get; }

    public IRuleContext EvaluationContext { get; }

    public IConflictResolutionStrategy Strategy { get; }

    public DateTimeOffset EvaluatedAt { get; }

    public IReadOnlyList<RuleDefinition> OrderedRules { get; }

    public List<RuleTrace> Traces { get; } = new();

    public List<RuleDefinition> MatchedRules { get; } = new();
}
```

### `src/RuleEngine/Simulation/DiffSimulator.cs`

```csharp
using RuleEngine.Domain.Rule;
using RuleEngine.Pipeline;

namespace RuleEngine.Simulation;

/// <summary>
/// İki kural seti versiyonunu (baseline vs candidate) aynı talep veri seti üzerinde
/// yan etkisiz (dry-run) olarak çalıştırıp karar ve onay rolü değişikliklerini raporlar.
/// </summary>
public sealed class DiffSimulator
{
    private readonly ApprovalPipeline _pipeline;

    public DiffSimulator(ApprovalPipeline? pipeline = null)
    {
        _pipeline = pipeline ?? new ApprovalPipeline();
    }

    public SimulationReport Compare(
        RuleSet baselineRuleSet,
        RuleSet candidateRuleSet,
        IEnumerable<SimulationCase> cases)
    {
        ArgumentNullException.ThrowIfNull(baselineRuleSet);
        ArgumentNullException.ThrowIfNull(candidateRuleSet);
        ArgumentNullException.ThrowIfNull(cases);

        var totalCases = 0;
        var changedItems = new List<SimulationDiffItem>();
        var transitions = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var simCase in cases)
        {
            totalCases++;

            var baselineResult = _pipeline.Execute(baselineRuleSet, simCase.Context);
            var candidateResult = _pipeline.Execute(candidateRuleSet, simCase.Context);

            var decisionChanged = baselineResult.Decision != candidateResult.Decision;
            var rolesChanged = !AreRolesEqual(baselineResult.ApproverRoles, candidateResult.ApproverRoles);

            if (!decisionChanged && !rolesChanged)
            {
                continue;
            }

            changedItems.Add(new SimulationDiffItem(
                CaseId: simCase.CaseId,
                Baseline: baselineResult,
                Candidate: candidateResult,
                DecisionChanged: decisionChanged,
                ApproverRolesChanged: rolesChanged));

            if (decisionChanged)
            {
                var key = $"{baselineResult.Decision} -> {candidateResult.Decision}";
                transitions[key] = transitions.TryGetValue(key, out var count) ? count + 1 : 1;
            }
        }

        return new SimulationReport(
            BaselineVersion: baselineRuleSet.Version,
            CandidateVersion: candidateRuleSet.Version,
            TotalCases: totalCases,
            UnchangedCount: totalCases - changedItems.Count,
            ChangedCount: changedItems.Count,
            DecisionTransitions: transitions,
            ChangedItems: changedItems);
    }

    private static bool AreRolesEqual(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        var leftSet = new HashSet<string>(left, StringComparer.OrdinalIgnoreCase);
        return right.All(leftSet.Contains);
    }
}
```

### `src/RuleEngine/Simulation/SimulationModels.cs`

```csharp
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Result;

namespace RuleEngine.Simulation;

public sealed record SimulationCase(string CaseId, IRuleContext Context)
{
    public static SimulationCase FromObject(string caseId, object contextObject) =>
        new(caseId, new ObjectRuleContext(contextObject));

    public static SimulationCase FromJson(string caseId, string json) =>
        new(caseId, JsonRuleContext.FromJson(json));
}

public sealed record SimulationDiffItem(
    string CaseId,
    EvaluationResult Baseline,
    EvaluationResult Candidate,
    bool DecisionChanged,
    bool ApproverRolesChanged
)
{
    public bool HasImpact => DecisionChanged || ApproverRolesChanged;
}

public sealed record SimulationReport(
    string BaselineVersion,
    string CandidateVersion,
    int TotalCases,
    int UnchangedCount,
    int ChangedCount,
    IReadOnlyDictionary<string, int> DecisionTransitions,
    IReadOnlyList<SimulationDiffItem> ChangedItems
);
```

---

## 3. CLI Uygulaması (src/RuleEngine.Cli)

### `src/RuleEngine.Cli/CliApplication.cs`

```csharp
using System.Text.Encodings.Web;
using System.Text.Json;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Engine;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using RuleEngine.Simulation;

namespace RuleEngine.Cli;

public static class CliApplication
{
    private static readonly JsonSerializerOptions JsonOutputOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length == 0 || IsHelpFlag(args[0]))
        {
            PrintUsage(stdout);
            return 0;
        }

        var command = args[0].Trim().ToLowerInvariant();
        var options = ParseOptions(args.Skip(1).ToArray());

        try
        {
            return command switch
            {
                "evaluate" => RunEvaluate(options, stdout, stderr),
                "diff" => RunDiff(options, stdout, stderr),
                _ => Fail($"Unknown command '{args[0]}'. Use '--help' to see available commands.", stderr)
            };
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or IOException or RuleParseException or RuleValidationException or JsonException or ArgumentException)
        {
            return Fail(ex.Message, stderr);
        }
    }

    private static int RunEvaluate(Dictionary<string, string> options, TextWriter stdout, TextWriter stderr)
    {
        if (!TryGetRequiredOption(options, "--rules", out var rulesPath, stderr) ||
            !TryGetRequiredOption(options, "--input", out var inputPath, stderr))
        {
            return 1;
        }

        var rulesJson = File.ReadAllText(rulesPath);
        var inputJson = File.ReadAllText(inputPath);

        var parser = new JsonRuleParser();
        var compiled = new CompiledRuleSet(parser.ParseAndValidate(rulesJson));
        var context = JsonRuleContext.FromJson(inputJson);

        var pipeline = new ApprovalPipeline();
        var result = pipeline.Execute(compiled, context);

        var payload = new
        {
            decision = FormatDecision(result.Decision),
            ruleSetVersion = result.RuleSetVersion,
            approverRoles = result.ApproverRoles,
            matchedRuleIds = result.MatchedRuleIds,
            reasons = result.Reasons,
            defaultApplied = result.DefaultApplied,
            trace = result.Trace.Select(t => new
            {
                ruleId = t.RuleId,
                ruleName = t.RuleName,
                matched = t.Matched,
                details = t.Details
            })
        };

        stdout.WriteLine(JsonSerializer.Serialize(payload, JsonOutputOptions));
        return 0;
    }

    private static int RunDiff(Dictionary<string, string> options, TextWriter stdout, TextWriter stderr)
    {
        if (!TryGetRequiredOption(options, "--old", out var oldPath, stderr) ||
            !TryGetRequiredOption(options, "--new", out var newPath, stderr) ||
            !TryGetRequiredOption(options, "--dataset", out var datasetPath, stderr))
        {
            return 1;
        }

        var parser = new JsonRuleParser();
        var baseline = parser.ParseAndValidate(File.ReadAllText(oldPath));
        var candidate = parser.ParseAndValidate(File.ReadAllText(newPath));

        var cases = LoadDatasetCases(File.ReadAllText(datasetPath));
        var simulator = new DiffSimulator();
        var report = simulator.Compare(baseline, candidate, cases);

        var payload = new
        {
            baselineVersion = report.BaselineVersion,
            candidateVersion = report.CandidateVersion,
            totalCases = report.TotalCases,
            unchangedCount = report.UnchangedCount,
            changedCount = report.ChangedCount,
            decisionTransitions = report.DecisionTransitions,
            changedItems = report.ChangedItems.Select(item => new
            {
                caseId = item.CaseId,
                decisionChanged = item.DecisionChanged,
                approverRolesChanged = item.ApproverRolesChanged,
                baselineDecision = FormatDecision(item.Baseline.Decision),
                candidateDecision = FormatDecision(item.Candidate.Decision),
                baselineApproverRoles = item.Baseline.ApproverRoles,
                candidateApproverRoles = item.Candidate.ApproverRoles
            })
        };

        stdout.WriteLine(JsonSerializer.Serialize(payload, JsonOutputOptions));
        return 0;
    }

    private static IReadOnlyList<SimulationCase> LoadDatasetCases(string datasetJson)
    {
        using var document = JsonDocument.Parse(datasetJson);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Dataset JSON root must be an array of request objects.");
        }

        var cases = new List<SimulationCase>();
        var index = 1;
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var context = JsonRuleContext.FromElement(item);
            var caseId = TryReadCaseId(context) ?? $"case-{index:D4}";
            cases.Add(new SimulationCase(caseId, context));
            index++;
        }

        return cases;
    }

    private static string? TryReadCaseId(IRuleContext context)
    {
        if (context.TryGetValue("requestId", out var reqId) && reqId is string s1 && !string.IsNullOrWhiteSpace(s1))
        {
            return s1;
        }

        if (context.TryGetValue("id", out var id) && id is string s2 && !string.IsNullOrWhiteSpace(s2))
        {
            return s2;
        }

        return null;
    }

    private static Dictionary<string, string> ParseOptions(string[] tokens)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < tokens.Length; i++)
        {
            var key = tokens[i];
            if (!key.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            if (i + 1 < tokens.Length && !tokens[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                map[key] = tokens[i + 1];
                i++;
            }
            else
            {
                map[key] = string.Empty;
            }
        }

        return map;
    }

    private static bool TryGetRequiredOption(
        Dictionary<string, string> options,
        string name,
        out string value,
        TextWriter stderr)
    {
        if (options.TryGetValue(name, out var found) && !string.IsNullOrWhiteSpace(found))
        {
            value = found;
            return true;
        }

        stderr.WriteLine($"Error: Missing required option '{name}'.");
        value = string.Empty;
        return false;
    }

    private static string FormatDecision(RuleDecision decision) => decision switch
    {
        RuleDecision.Allow => "ALLOW",
        RuleDecision.Deny => "DENY",
        RuleDecision.RequireApproval => "REQUIRE_APPROVAL",
        _ => decision.ToString().ToUpperInvariant()
    };

    private static bool IsHelpFlag(string token) =>
        token is "-h" or "--help" or "help";

    private static int Fail(string message, TextWriter stderr)
    {
        stderr.WriteLine($"Error: {message}");
        return 1;
    }

    private static void PrintUsage(TextWriter stdout)
    {
        stdout.WriteLine("RuleEngine CLI");
        stdout.WriteLine("Usage:");
        stdout.WriteLine("  evaluate --rules <rules.json> --input <request.json>");
        stdout.WriteLine("  diff     --old <v1.json> --new <v2.json> --dataset <dataset.json>");
    }
}
```

### `src/RuleEngine.Cli/Program.cs`

```csharp
using RuleEngine.Cli;

return CliApplication.Run(args, Console.Out, Console.Error);
```

---

## 4. Sentetik Örnekler (samples)

### `samples/dataset.json`

```json
[
  {
    "requestId": "EXP-2026-0001",
    "amount": 2500,
    "currency": "TRY",
    "department": "Engineering",
    "requesterRole": "Developer",
    "isWeekend": false,
    "hasReceipt": true
  },
  {
    "requestId": "EXP-2026-0002",
    "amount": 8500,
    "currency": "TRY",
    "department": "Engineering",
    "requesterRole": "SeniorDeveloper",
    "isWeekend": false,
    "hasReceipt": true
  },
  {
    "requestId": "EXP-2026-0003",
    "amount": 18500,
    "currency": "TRY",
    "department": "Engineering",
    "requesterRole": "SeniorDeveloper",
    "isWeekend": false,
    "hasReceipt": true
  },
  {
    "requestId": "EXP-2026-0004",
    "amount": 9000,
    "currency": "TRY",
    "department": "Engineering",
    "requesterRole": "Developer",
    "isWeekend": false,
    "hasReceipt": false
  }
]
```

### `samples/request.json`

```json
{
  "requestId": "EXP-2026-0042",
  "amount": 18500,
  "currency": "TRY",
  "department": "Engineering",
  "requesterRole": "SeniorDeveloper",
  "isWeekend": false,
  "hasReceipt": true
}
```

### `samples/rules-v1.json`

```json
{
  "version": "1.0",
  "conflictPolicy": "DENY_OVERRIDES",
  "rules": [
    {
      "id": "R-001",
      "name": "Faturasız Yüksek Tutar Reddi",
      "priority": 100,
      "condition": {
        "all": [
          { "field": "amount", "operator": "gt", "value": 5000 },
          { "field": "hasReceipt", "operator": "eq", "value": false }
        ]
      },
      "action": {
        "decision": "DENY",
        "reason": "5000 TRY üzerindeki masraflarda fatura zorunludur."
      }
    },
    {
      "id": "R-002",
      "name": "Mühendislik Yönetici Onayı",
      "priority": 50,
      "condition": {
        "all": [
          { "field": "department", "operator": "in", "value": ["Engineering", "Platform"] },
          { "field": "amount", "operator": "gt", "value": 10000 },
          { "not": { "field": "requesterRole", "operator": "eq", "value": "VP" } }
        ]
      },
      "action": {
        "decision": "REQUIRE_APPROVAL",
        "approverRole": "EngineeringManager",
        "reason": "10000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir."
      }
    }
  ]
}
```

### `samples/rules-v2.json`

```json
{
  "version": "2.0",
  "conflictPolicy": "DENY_OVERRIDES",
  "rules": [
    {
      "id": "R-001",
      "name": "Faturasız Yüksek Tutar Reddi",
      "priority": 100,
      "condition": {
        "all": [
          { "field": "amount", "operator": "gt", "value": 5000 },
          { "field": "hasReceipt", "operator": "eq", "value": false }
        ]
      },
      "action": {
        "decision": "DENY",
        "reason": "5000 TRY üzerindeki masraflarda fatura zorunludur."
      }
    },
    {
      "id": "R-002",
      "name": "Mühendislik Yönetici Onayı (Yeni Eşik)",
      "priority": 50,
      "condition": {
        "all": [
          { "field": "department", "operator": "in", "value": ["Engineering", "Platform"] },
          { "field": "amount", "operator": "gt", "value": 7000 },
          { "not": { "field": "requesterRole", "operator": "eq", "value": "VP" } }
        ]
      },
      "action": {
        "decision": "REQUIRE_APPROVAL",
        "approverRole": "EngineeringManager",
        "reason": "7000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir."
      }
    },
    {
      "id": "R-003",
      "name": "Faturalı Küçük Masraf Otomatik Onay",
      "priority": 20,
      "condition": {
        "all": [
          { "field": "amount", "operator": "lte", "value": 5000 },
          { "field": "hasReceipt", "operator": "eq", "value": true }
        ]
      },
      "action": {
        "decision": "ALLOW",
        "reason": "5000 TRY ve altı faturalı masraflar otomatik onaylanır."
      }
    }
  ]
}
```

---

## 5. Test Paketi (tests/RuleEngine.Tests)

### `tests/RuleEngine.Tests/Integration/ApprovalPipelineTests.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class ApprovalPipelineTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly ApprovalPipeline _pipeline = new();

    private RuleSet LoadSampleRuleSet()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        return _parser.Parse(File.ReadAllText(fixturePath));
    }

    [Fact]
    public void Execute_ShouldReturnRequireApprovalWithFullTrace_ForSampleExpenseRequest()
    {
        var ruleSet = LoadSampleRuleSet();
        var request = new ExpenseRequest(
            RequestId: "EXP-2026-0042",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: true
        );

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.RequireApproval, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "EngineeringManager" }, result.ApproverRoles);
        Assert.Equal(new[] { "R-002" }, result.MatchedRuleIds);
        Assert.Equal(2, result.Trace.Count);
        Assert.False(result.Trace[0].Matched);
        Assert.True(result.Trace[1].Matched);
    }

    [Fact]
    public void Execute_ShouldShortCircuitOnDeny_WithoutEvaluatingLowerPriorityRules()
    {
        var ruleSet = LoadSampleRuleSet();
        var requestWithoutReceipt = new ExpenseRequest(
            RequestId: "EXP-2026-0043",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: false
        );

        var result = _pipeline.Execute(ruleSet, requestWithoutReceipt);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Empty(result.ApproverRoles);
        Assert.Equal(new[] { "R-001" }, result.MatchedRuleIds);
        // R-001 (priority 100) DENY ile kısa devre yaptığı için R-002 (priority 50) değerlendirilmemelidir.
        Assert.Single(result.Trace);
        Assert.Equal("R-001", result.Trace[0].RuleId);
        Assert.True(result.Trace[0].Matched);
    }

    [Fact]
    public void Execute_ShouldApplyDefaultDeny_WhenRuleSetIsEmpty()
    {
        var emptyRuleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, Array.Empty<RuleDefinition>());
        var request = new ExpenseRequest("EXP-0001", 100m, "TRY", "HR", "Specialist", false, true);

        var result = _pipeline.Execute(emptyRuleSet, request);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Empty(result.MatchedRuleIds);
        Assert.Empty(result.Trace);
    }

    [Fact]
    public void Execute_ShouldApplyDefaultDeny_WhenNoRuleMatches()
    {
        var ruleSet = LoadSampleRuleSet();
        var smallMarketingRequest = new ExpenseRequest(
            RequestId: "EXP-2026-0044",
            Amount: 1500m,
            Currency: "TRY",
            Department: "Marketing",
            RequesterRole: "Specialist",
            IsWeekend: false,
            HasReceipt: true
        );

        var result = _pipeline.Execute(ruleSet, smallMarketingRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Empty(result.MatchedRuleIds);
        Assert.Equal(2, result.Trace.Count);
        Assert.All(result.Trace, t => Assert.False(t.Matched));
    }

    [Fact]
    public void Execute_ShouldEvaluateRulesInDescendingPriorityOrder()
    {
        var lowPriorityAllow = new RuleDefinition(
            Id: "R-LOW",
            Name: "Düşük Öncelikli İzin",
            Priority: 10,
            Condition: new LeafCondition("amount", "gt", 100m),
            Action: new RuleAction(RuleDecision.Allow, "İzin verildi"));

        var highPriorityDeny = new RuleDefinition(
            Id: "R-HIGH",
            Name: "Yüksek Öncelikli Ret",
            Priority: 200,
            Condition: new LeafCondition("isWeekend", "eq", true),
            Action: new RuleAction(RuleDecision.Deny, "Hafta sonu masrafı reddedildi"));

        // Kural listesinde düşük öncelikli kural önce tanımlansa bile yüksek öncelikli kural önce çalışmalıdır.
        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { lowPriorityAllow, highPriorityDeny });
        var request = new ExpenseRequest("EXP-0045", 500m, "TRY", "Engineering", "Developer", true, true);

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.Equal(new[] { "R-HIGH" }, result.MatchedRuleIds);
        Assert.Single(result.Trace);
        Assert.Equal("R-HIGH", result.Trace[0].RuleId);
    }

    [Fact]
    public void Execute_ShouldCollectDistinctApproverRoles_WhenMultipleApprovalRulesMatch()
    {
        var managerApproval = new RuleDefinition(
            Id: "R-MGR",
            Name: "Yönetici Onayı",
            Priority: 80,
            Condition: new LeafCondition("amount", "gt", 10000m),
            Action: new RuleAction(RuleDecision.RequireApproval, "Yönetici onayı gerekli", "EngineeringManager"));

        var financeApproval = new RuleDefinition(
            Id: "R-FIN",
            Name: "Finans Onayı",
            Priority: 60,
            Condition: new LeafCondition("amount", "gt", 15000m),
            Action: new RuleAction(RuleDecision.RequireApproval, "Finans onayı gerekli", "FinanceDirector"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { financeApproval, managerApproval });
        var request = new ExpenseRequest("EXP-0046", 20000m, "TRY", "Engineering", "Lead", false, true);

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.RequireApproval, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "EngineeringManager", "FinanceDirector" }, result.ApproverRoles);
        Assert.Equal(new[] { "R-MGR", "R-FIN" }, result.MatchedRuleIds);
    }

    [Fact]
    public void Execute_ShouldReturnAllow_WhenOnlyAllowRulesMatch()
    {
        var allowRule = new RuleDefinition(
            Id: "R-ALLOW",
            Name: "Faturalı Küçük Masraf Otomatik Onay",
            Priority: 50,
            Condition: new AllCondition(new ConditionNode[]
            {
                new LeafCondition("hasReceipt", "eq", true),
                new LeafCondition("currency", "eq", "TRY")
            }),
            Action: new RuleAction(RuleDecision.Allow, "Otomatik onaylandı"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { allowRule });
        var request = new ExpenseRequest("EXP-0047", 400m, "TRY", "Engineering", "Developer", false, true);

        var result = _pipeline.Execute(ruleSet, request);

        Assert.Equal(RuleDecision.Allow, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Empty(result.ApproverRoles);
        Assert.Equal(new[] { "R-ALLOW" }, result.MatchedRuleIds);
    }
}
```

### `tests/RuleEngine.Tests/Integration/CliApplicationTests.cs`

```csharp
using System.Text.Json;
using RuleEngine.Cli;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class CliApplicationTests
{
    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void EvaluateCommand_ShouldOutputDecisionAndTraceJson()
    {
        var rulesPath = Path.Combine(RepoRoot, "samples", "rules-v1.json");
        var inputPath = Path.Combine(RepoRoot, "samples", "request.json");

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = CliApplication.Run(
            new[] { "evaluate", "--rules", rulesPath, "--input", inputPath },
            stdout,
            stderr);

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());

        using var doc = JsonDocument.Parse(stdout.ToString());
        Assert.Equal("REQUIRE_APPROVAL", doc.RootElement.GetProperty("decision").GetString());
        Assert.Equal("1.0", doc.RootElement.GetProperty("ruleSetVersion").GetString());
        Assert.Equal("EngineeringManager", doc.RootElement.GetProperty("approverRoles")[0].GetString());
        Assert.Equal("R-002", doc.RootElement.GetProperty("matchedRuleIds")[0].GetString());
        Assert.Equal(2, doc.RootElement.GetProperty("trace").GetArrayLength());
    }

    [Fact]
    public void DiffCommand_ShouldOutputImpactAnalysisJson()
    {
        var oldPath = Path.Combine(RepoRoot, "samples", "rules-v1.json");
        var newPath = Path.Combine(RepoRoot, "samples", "rules-v2.json");
        var datasetPath = Path.Combine(RepoRoot, "samples", "dataset.json");

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = CliApplication.Run(
            new[] { "diff", "--old", oldPath, "--new", newPath, "--dataset", datasetPath },
            stdout,
            stderr);

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());

        using var doc = JsonDocument.Parse(stdout.ToString());
        Assert.Equal("1.0", doc.RootElement.GetProperty("baselineVersion").GetString());
        Assert.Equal("2.0", doc.RootElement.GetProperty("candidateVersion").GetString());
        Assert.Equal(4, doc.RootElement.GetProperty("totalCases").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("changedCount").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("unchangedCount").GetInt32());
    }

    [Fact]
    public void Run_ShouldReturnNonZero_WhenRequiredArgumentsAreMissingOrCommandIsUnknown()
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var missingArgsCode = CliApplication.Run(new[] { "evaluate", "--rules", "missing.json" }, stdout, stderr);
        Assert.Equal(1, missingArgsCode);
        Assert.Contains("--input", stderr.ToString());

        using var stderr2 = new StringWriter();
        var unknownCmdCode = CliApplication.Run(new[] { "unknown" }, stdout, stderr2);
        Assert.Equal(1, unknownCmdCode);
        Assert.Contains("Unknown command", stderr2.ToString());
    }
}
```

### `tests/RuleEngine.Tests/Integration/CompiledRuleSetAndBenchmarkTests.cs`

```csharp
using System.Diagnostics;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Engine;
using RuleEngine.Pipeline;
using Xunit;
using Xunit.Abstractions;

namespace RuleEngine.Tests.Integration;

public sealed class CompiledRuleSetAndBenchmarkTests
{
    private readonly ITestOutputHelper _output;

    public CompiledRuleSetAndBenchmarkTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private static string ReadSampleFixtureJson()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        return File.ReadAllText(fixturePath);
    }

    [Fact]
    public void RuleSetCache_ShouldParseOnceAndReuseImmutableCompiledInstance()
    {
        var json = ReadSampleFixtureJson();
        var cache = new RuleSetCache();

        var first = cache.GetOrAdd("expense-v1", json);
        for (var i = 0; i < 5; i++)
        {
            var cached = cache.GetOrAdd("expense-v1", json);
            Assert.Same(first, cached);
        }

        Assert.Equal(1, cache.Count);
        Assert.Equal(1, cache.CacheMisses);
        Assert.Equal(5, cache.CacheHits);

        Assert.True(cache.Invalidate("expense-v1"));
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void RuleSetCache_ShouldDeduplicateByContentHash()
    {
        var json = ReadSampleFixtureJson();
        var cache = new RuleSetCache();

        var first = cache.GetOrAddByContentHash(json);
        var second = cache.GetOrAddByContentHash(json);

        Assert.Same(first, second);
        Assert.Equal(1, cache.CacheMisses);
        Assert.Equal(1, cache.CacheHits);
    }

    [Fact]
    public void CompiledRuleSet_ShouldExceed10000EvaluationsPerSecond()
    {
        var json = ReadSampleFixtureJson();
        var cache = new RuleSetCache();
        var compiled = cache.GetOrAdd("bench-v1", json);
        var pipeline = new ApprovalPipeline();

        var request = new ExpenseRequest(
            RequestId: "EXP-BENCH-0001",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: true);

        // JIT warmup
        for (var i = 0; i < 200; i++)
        {
            var warmupResult = pipeline.Execute(compiled, request);
            Assert.Equal(RuleDecision.RequireApproval, warmupResult.Decision);
        }

        const int iterations = 10_000;
        var sw = Stopwatch.StartNew();
        for (var i = 0; i < iterations; i++)
        {
            var result = pipeline.Execute(compiled, request);
            if (result.Decision != RuleDecision.RequireApproval)
            {
                Assert.Fail($"Unexpected decision at iteration {i}: {result.Decision}");
            }
        }
        sw.Stop();

        var evalsPerSecond = iterations / sw.Elapsed.TotalSeconds;
        _output.WriteLine($"Benchmark: {iterations:N0} evaluations in {sw.Elapsed.TotalMilliseconds:F2} ms ({evalsPerSecond:N0} evals/sec)");

        Assert.True(
            evalsPerSecond >= 10_000,
            $"Expected >= 10,000 evaluations/sec, but measured {evalsPerSecond:N0} evals/sec ({sw.Elapsed.TotalMilliseconds:F2} ms).");
    }
}
```

### `tests/RuleEngine.Tests/Integration/ConflictPolicyTests.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Pipeline;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class ConflictPolicyTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0100",
        Amount: 15000m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "SeniorDeveloper",
        IsWeekend: true,
        HasReceipt: true);

    private readonly ApprovalPipeline _pipeline = new();

    private static RuleDefinition[] BuildConflictingRules() =>
        new[]
        {
            // Listede ilk sırada ama önceliği düşük (10)
            new RuleDefinition(
                Id: "R-ALLOW-FIRST",
                Name: "Faturalı Masraf İzni",
                Priority: 10,
                Condition: new LeafCondition("hasReceipt", "eq", true),
                Action: new RuleAction(RuleDecision.Allow, "Fatura mevcut.")),

            // Listede ikinci sırada, orta öncelikli (50)
            new RuleDefinition(
                Id: "R-APPROVAL-MID",
                Name: "Yüksek Tutar Yönetici Onayı",
                Priority: 50,
                Condition: new LeafCondition("amount", "gt", 10000m),
                Action: new RuleAction(RuleDecision.RequireApproval, "Yönetici onayı gerekir.", "EngineeringManager")),

            // Listede üçüncü sırada, en yüksek öncelikli (100)
            new RuleDefinition(
                Id: "R-DENY-HIGH",
                Name: "Hafta Sonu Reddi",
                Priority: 100,
                Condition: new LeafCondition("isWeekend", "eq", true),
                Action: new RuleAction(RuleDecision.Deny, "Hafta sonu harcaması yasaktır."))
        };

    [Fact]
    public void DenyOverrides_ShouldOverrideHigherPriorityAllow_WhenLowerPriorityDenyMatches()
    {
        var highPriorityAllow = new RuleDefinition(
            Id: "R-ALLOW-HIGH",
            Name: "Yüksek Öncelikli İzin",
            Priority: 200,
            Condition: new LeafCondition("hasReceipt", "eq", true),
            Action: new RuleAction(RuleDecision.Allow, "Fatura var."));

        var lowPriorityDeny = new RuleDefinition(
            Id: "R-DENY-LOW",
            Name: "Düşük Öncelikli Ret",
            Priority: 10,
            Condition: new LeafCondition("isWeekend", "eq", true),
            Action: new RuleAction(RuleDecision.Deny, "Hafta sonu reddi."));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { highPriorityAllow, lowPriorityDeny });

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.Equal(new[] { "R-DENY-LOW" }, result.MatchedRuleIds);
        Assert.Equal(2, result.Trace.Count);
    }

    [Fact]
    public void FirstMatch_ShouldUseDefinitionOrderAndShortCircuitOnFirstMatch()
    {
        var ruleSet = new RuleSet("1.0", ConflictPolicy.FirstMatch, BuildConflictingRules());

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Allow, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "R-ALLOW-FIRST" }, result.MatchedRuleIds);
        // İlk kural eşleştiği için diğer 2 kural değerlendirilmemelidir.
        Assert.Single(result.Trace);
    }

    [Fact]
    public void HighestPriority_ShouldIgnoreLowerPriorityDeny_WhenHigherPriorityAllowMatches()
    {
        var lowPriorityDeny = new RuleDefinition(
            Id: "R-DENY-LOW",
            Name: "Düşük Öncelikli Ret",
            Priority: 10,
            Condition: new LeafCondition("isWeekend", "eq", true),
            Action: new RuleAction(RuleDecision.Deny, "Hafta sonu reddi."));

        var highPriorityAllow = new RuleDefinition(
            Id: "R-ALLOW-HIGH",
            Name: "Yüksek Öncelikli İzin",
            Priority: 200,
            Condition: new LeafCondition("hasReceipt", "eq", true),
            Action: new RuleAction(RuleDecision.Allow, "VIP faturalı izin."));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.HighestPriority, new[] { lowPriorityDeny, highPriorityAllow });

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Allow, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(new[] { "R-ALLOW-HIGH" }, result.MatchedRuleIds);
        Assert.Single(result.Trace);
    }

    [Fact]
    public void CollectAll_ShouldEvaluateEveryRuleWithoutShortCircuitAndAggregateResults()
    {
        var ruleSet = new RuleSet("1.0", ConflictPolicy.CollectAll, BuildConflictingRules());

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.False(result.DefaultApplied);
        Assert.Equal(3, result.Trace.Count);
        Assert.Equal(new[] { "R-DENY-HIGH", "R-APPROVAL-MID", "R-ALLOW-FIRST" }, result.MatchedRuleIds);
        Assert.Equal(new[] { "EngineeringManager" }, result.ApproverRoles);
        Assert.Equal(3, result.Reasons.Count);
    }

    [Theory]
    [InlineData(ConflictPolicy.DenyOverrides)]
    [InlineData(ConflictPolicy.FirstMatch)]
    [InlineData(ConflictPolicy.HighestPriority)]
    [InlineData(ConflictPolicy.CollectAll)]
    public void AllPolicies_ShouldApplyDefaultDeny_WhenNoRuleMatches(ConflictPolicy policy)
    {
        var nonMatchingRule = new RuleDefinition(
            Id: "R-NONE",
            Name: "Eşleşmeyen Kural",
            Priority: 10,
            Condition: new LeafCondition("currency", "eq", "EUR"),
            Action: new RuleAction(RuleDecision.Allow, "EUR izni."));

        var ruleSet = new RuleSet("1.0", policy, new[] { nonMatchingRule });

        var result = _pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Empty(result.MatchedRuleIds);
    }
}
```

### `tests/RuleEngine.Tests/Integration/DiffSimulatorTests.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Parser;
using RuleEngine.Simulation;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class DiffSimulatorTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly DiffSimulator _simulator = new();

    private RuleSet LoadV1RuleSet()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        return _parser.ParseAndValidate(File.ReadAllText(fixturePath));
    }

    [Fact]
    public void Compare_ShouldReportExactImpactAcross100SyntheticExpenseRequests()
    {
        var v1 = LoadV1RuleSet();

        // v2: 7000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir (v1'de 10000 idi)
        // ve 5000 TRY ve altı faturalı masraflar otomatik ALLOW edilir.
        const string v2Json = """
        {
          "version": "2.0",
          "conflictPolicy": "DENY_OVERRIDES",
          "rules": [
            {
              "id": "R-001",
              "name": "Faturasız Yüksek Tutar Reddi",
              "priority": 100,
              "condition": {
                "all": [
                  { "field": "amount", "operator": "gt", "value": 5000 },
                  { "field": "hasReceipt", "operator": "eq", "value": false }
                ]
              },
              "action": { "decision": "DENY", "reason": "5000 TRY üzeri faturasız masraf reddi." }
            },
            {
              "id": "R-002",
              "name": "Mühendislik Yönetici Onayı (Yeni Eşik)",
              "priority": 50,
              "condition": {
                "all": [
                  { "field": "department", "operator": "in", "value": ["Engineering", "Platform"] },
                  { "field": "amount", "operator": "gt", "value": 7000 },
                  { "not": { "field": "requesterRole", "operator": "eq", "value": "VP" } }
                ]
              },
              "action": {
                "decision": "REQUIRE_APPROVAL",
                "approverRole": "EngineeringManager",
                "reason": "7000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir."
              }
            },
            {
              "id": "R-003",
              "name": "Faturalı Küçük Masraf Otomatik Onay",
              "priority": 20,
              "condition": {
                "all": [
                  { "field": "amount", "operator": "lte", "value": 5000 },
                  { "field": "hasReceipt", "operator": "eq", "value": true }
                ]
              },
              "action": { "decision": "ALLOW", "reason": "5000 TRY ve altı faturalı masraf otomatik onay." }
            }
          ]
        }
        """;

        var v2 = _parser.ParseAndValidate(v2Json);

        // 100 deterministik sentetik talep: tutarlar 1000, 1200, 1400, ..., 20800 TRY
        var cases = Enumerable.Range(0, 100)
            .Select(i =>
            {
                var amount = 1000m + (i * 200m);
                var request = new ExpenseRequest(
                    RequestId: $"EXP-SIM-{i + 1:D4}",
                    Amount: amount,
                    Currency: "TRY",
                    Department: "Engineering",
                    RequesterRole: "SeniorDeveloper",
                    IsWeekend: false,
                    HasReceipt: true);

                return SimulationCase.FromObject(request.RequestId, request);
            })
            .ToArray();

        var report = _simulator.Compare(v1, v2, cases);

        Assert.Equal("1.0", report.BaselineVersion);
        Assert.Equal("2.0", report.CandidateVersion);
        Assert.Equal(100, report.TotalCases);
        Assert.Equal(100, report.ChangedCount + report.UnchangedCount);

        // 1000..5000 (21 adet: i=0..20) -> v1: DefaultDeny, v2: Allow
        Assert.Equal(21, report.DecisionTransitions["Deny -> Allow"]);
        // 7200..10000 (15 adet: i=31..45) -> v1: DefaultDeny, v2: RequireApproval
        Assert.Equal(15, report.DecisionTransitions["Deny -> RequireApproval"]);
        Assert.Equal(36, report.ChangedCount);
        Assert.Equal(64, report.UnchangedCount);
        Assert.All(report.ChangedItems, item =>
        {
            Assert.True(item.HasImpact);
            Assert.NotEmpty(item.Baseline.Trace);
            Assert.NotEmpty(item.Candidate.Trace);
        });
    }

    [Fact]
    public void Compare_ShouldReportZeroChanges_WhenBaselineAndCandidateAreIdentical()
    {
        var v1 = LoadV1RuleSet();
        var cases = new[]
        {
            SimulationCase.FromObject("EXP-1", new ExpenseRequest("EXP-1", 18500m, "TRY", "Engineering", "SeniorDeveloper", false, true)),
            SimulationCase.FromObject("EXP-2", new ExpenseRequest("EXP-2", 6000m, "TRY", "Engineering", "SeniorDeveloper", false, false))
        };

        var report = _simulator.Compare(v1, v1, cases);

        Assert.Equal(2, report.TotalCases);
        Assert.Equal(0, report.ChangedCount);
        Assert.Equal(2, report.UnchangedCount);
        Assert.Empty(report.ChangedItems);
        Assert.Empty(report.DecisionTransitions);
    }

    [Fact]
    public void Compare_ShouldDetectApproverRoleChange_EvenWhenDecisionRemainsRequireApproval()
    {
        var baseRule = new RuleDefinition(
            "R-1",
            "Onay",
            50,
            new LeafCondition("amount", "gt", 10000m),
            new RuleAction(RuleDecision.RequireApproval, "Yönetici onayı", "EngineeringManager"));

        var extraFinanceRule = new RuleDefinition(
            "R-2",
            "Ek Finans Onayı",
            40,
            new LeafCondition("amount", "gt", 15000m),
            new RuleAction(RuleDecision.RequireApproval, "Finans onayı", "FinanceDirector"));

        var v1 = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { baseRule });
        var v2 = new RuleSet("1.1", ConflictPolicy.DenyOverrides, new[] { baseRule, extraFinanceRule });

        var cases = new[]
        {
            SimulationCase.FromObject("EXP-BIG", new ExpenseRequest("EXP-BIG", 20000m, "TRY", "Engineering", "Lead", false, true))
        };

        var report = _simulator.Compare(v1, v2, cases);

        Assert.Equal(1, report.ChangedCount);
        Assert.Empty(report.DecisionTransitions);
        var diff = Assert.Single(report.ChangedItems);
        Assert.False(diff.DecisionChanged);
        Assert.True(diff.ApproverRolesChanged);
        Assert.Equal(new[] { "EngineeringManager" }, diff.Baseline.ApproverRoles);
        Assert.Equal(new[] { "EngineeringManager", "FinanceDirector" }, diff.Candidate.ApproverRoles);
    }
}
```

### `tests/RuleEngine.Tests/Integration/RuleVersioningAndClockTests.cs`

```csharp
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Domain.Time;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using Xunit;

namespace RuleEngine.Tests.Integration;

public sealed class RuleVersioningAndClockTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0200",
        Amount: 4000m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "Developer",
        IsWeekend: false,
        HasReceipt: true);

    private readonly JsonRuleParser _parser = new();

    [Fact]
    public void Pipeline_ShouldSkipRuleOutsideEffectiveWindow_AndActivateOnExactBoundaries()
    {
        const string json = """
        {
          "version": "2.1",
          "conflictPolicy": "DENY_OVERRIDES",
          "rules": [
            {
              "id": "R-Q1-CAMPAIGN",
              "name": "Q1 Faturalı Masraf Otomatik Onay",
              "priority": 50,
              "effectiveFrom": "2026-01-01T00:00:00Z",
              "effectiveTo": "2026-03-31T23:59:59Z",
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Q1 otomatik onay politikası." }
            }
          ]
        }
        """;

        var ruleSet = _parser.ParseAndValidate(json);
        var clock = new FixedClock(new DateTimeOffset(2025, 12, 31, 23, 59, 59, TimeSpan.Zero));
        var pipeline = new ApprovalPipeline(clock: clock);

        // 1) Geçerlilik başlangıcından 1 saniye önce -> INACTIVE_RULE + default-deny
        var beforeResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Deny, beforeResult.Decision);
        Assert.True(beforeResult.DefaultApplied);
        Assert.Equal("2.1", beforeResult.RuleSetVersion);
        Assert.Single(beforeResult.Trace);
        Assert.Equal("INACTIVE_RULE", beforeResult.Trace[0].RootNode.FailureReason);

        // 2) Tam başlangıç sınırında -> ALLOW
        clock.UtcNow = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var startResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Allow, startResult.Decision);
        Assert.False(startResult.DefaultApplied);
        Assert.Equal("2.1", startResult.RuleSetVersion);

        // 3) Tam bitiş sınırında -> ALLOW
        clock.UtcNow = new DateTimeOffset(2026, 3, 31, 23, 59, 59, TimeSpan.Zero);
        var endResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Allow, endResult.Decision);

        // 4) Bitişten 1 saniye sonra -> INACTIVE_RULE + default-deny
        clock.UtcNow = new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);
        var afterResult = pipeline.Execute(ruleSet, SampleRequest);
        Assert.Equal(RuleDecision.Deny, afterResult.Decision);
        Assert.True(afterResult.DefaultApplied);
        Assert.Equal("INACTIVE_RULE", afterResult.Trace[0].RootNode.FailureReason);
    }

    [Fact]
    public void Pipeline_ShouldApplyDefaultDenyImmediately_WhenRuleSetItselfIsExpired()
    {
        const string json = """
        {
          "version": "1.5-legacy",
          "effectiveFrom": "2025-01-01T00:00:00Z",
          "effectiveTo": "2025-12-31T23:59:59Z",
          "rules": [
            {
              "id": "R-LEGACY",
              "name": "Eski İzin",
              "priority": 10,
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Eski kural." }
            }
          ]
        }
        """;

        var ruleSet = _parser.ParseAndValidate(json);
        var clock = new FixedClock(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var pipeline = new ApprovalPipeline(clock: clock);

        var result = pipeline.Execute(ruleSet, SampleRequest);

        Assert.Equal(RuleDecision.Deny, result.Decision);
        Assert.True(result.DefaultApplied);
        Assert.Equal("1.5-legacy", result.RuleSetVersion);
        Assert.Empty(result.Trace);
    }

    [Fact]
    public void Validator_ShouldRejectInvertedEffectiveDateWindow()
    {
        const string json = """
        {
          "version": "1.0",
          "effectiveFrom": "2026-12-31T00:00:00Z",
          "effectiveTo": "2026-01-01T00:00:00Z",
          "rules": [
            {
              "id": "R-BAD-DATE",
              "name": "Ters Tarih Aralığı",
              "priority": 10,
              "effectiveFrom": "2026-06-01T00:00:00Z",
              "effectiveTo": "2026-05-01T00:00:00Z",
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Test" }
            }
          ]
        }
        """;

        var ex = Assert.Throws<RuleValidationException>(() => _parser.ParseAndValidate(json));

        Assert.Equal(2, ex.Errors.Count);
        Assert.All(ex.Errors, e => Assert.Equal("INVALID_EFFECTIVE_WINDOW", e.Code));
    }

    [Fact]
    public void Parser_ShouldThrowRuleParseException_WhenEffectiveDateFormatIsInvalid()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-MALFORMED-DATE",
              "name": "Bozuk Tarih",
              "priority": 10,
              "effectiveFrom": "not-a-date",
              "condition": { "field": "hasReceipt", "operator": "eq", "value": true },
              "action": { "decision": "ALLOW", "reason": "Test" }
            }
          ]
        }
        """;

        Assert.Throws<RuleParseException>(() => _parser.Parse(json));
    }
}
```

### `tests/RuleEngine.Tests/Unit/Context/SafeContextAndTypeConsistencyTests.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Engine;
using RuleEngine.Operators;
using Xunit;

namespace RuleEngine.Tests.Unit.Context;

public sealed class SafeContextAndTypeConsistencyTests
{
    private sealed record DepartmentInfo(string Code, string Name);
    private sealed record UserInfo(string FullName, DepartmentInfo? Department);
    private sealed record NestedRequest(string RequestId, decimal Amount, UserInfo? User, string? ReceiptNumber);

    private readonly RuleEvaluator _evaluator = new();
    private readonly OperatorRegistry _registry = OperatorRegistry.CreateDefault();

    [Fact]
    public void ObjectRuleContext_ShouldReadNestedDotNotation_CaseInsensitively()
    {
        var request = new NestedRequest(
            RequestId: "EXP-NEST-1",
            Amount: 12000m,
            User: new UserInfo("Ada Lovelace", new DepartmentInfo("ENG-01", "Engineering")),
            ReceiptNumber: null);

        var context = new ObjectRuleContext(request);

        Assert.True(context.TryGetValue("user.department.code", out var code));
        Assert.Equal("ENG-01", code);

        Assert.True(context.TryGetValue("USER.Department.Name", out var name));
        Assert.Equal("Engineering", name);

        // Final property exists with null value -> TryGetValue returns true, value is null.
        Assert.True(context.TryGetValue("receiptNumber", out var receipt));
        Assert.Null(receipt);
    }

    [Fact]
    public void ObjectRuleContext_ShouldReturnFieldMissing_WhenIntermediateNodeIsNullOrPathIsMalformed()
    {
        var requestWithNullDept = new NestedRequest(
            RequestId: "EXP-NEST-2",
            Amount: 12000m,
            User: new UserInfo("Grace Hopper", Department: null),
            ReceiptNumber: "RCP-1");

        var context = new ObjectRuleContext(requestWithNullDept);

        var trace = _evaluator.EvaluateNode(
            new LeafCondition("user.department.code", "eq", "ENG-01"),
            context);

        Assert.False(trace.Matched);
        Assert.Equal("FIELD_MISSING", trace.FailureReason);

        Assert.False(context.TryGetValue("", out _));
        Assert.False(context.TryGetValue("   ", out _));
        Assert.False(context.TryGetValue("user..code", out _));
        Assert.False(context.TryGetValue(".amount", out _));
        Assert.False(context.TryGetValue("amount.", out _));
    }

    [Fact]
    public void JsonRuleContext_ShouldEvaluateNestedJsonPayload_WithoutExceptions()
    {
        const string json = """
        {
          "requestId": "EXP-JSON-99",
          "amount": 25000,
          "user": {
            "role": "StaffEngineer",
            "department": {
              "code": "PLAT-02"
            }
          },
          "optionalNote": null
        }
        """;

        var context = JsonRuleContext.FromJson(json);

        var condition = new AllCondition(new ConditionNode[]
        {
            new LeafCondition("user.department.code", "in", new[] { "ENG-01", "PLAT-02" }),
            new LeafCondition("amount", "gt", 20000m),
            new LeafCondition("optionalNote", "eq", null)
        });

        var trace = _evaluator.EvaluateNode(condition, context);

        Assert.True(trace.Matched);
        Assert.Contains("user.department.code(PLAT-02) in [ENG-01,PLAT-02]: PASS", trace.Summary);
        Assert.Contains("optionalNote(null) eq null: PASS", trace.Summary);

        var missingTrace = _evaluator.EvaluateNode(
            new LeafCondition("user.manager.email", "eq", "boss@example.com"),
            context);

        Assert.False(missingTrace.Matched);
        Assert.Equal("FIELD_MISSING", missingTrace.FailureReason);
    }

    [Theory]
    [InlineData("eq", "100", 100)]
    [InlineData("eq", true, 1)]
    [InlineData("eq", "true", true)]
    [InlineData("gt", "100", 50)]
    [InlineData("gt", true, 0)]
    [InlineData("gt", null, 50)]
    [InlineData("gt", 50, null)]
    [InlineData("in", "ENG", "ENG")]
    public void Operators_ShouldFailWithTypeMismatch_OnIncompatibleTypes(
        string opName,
        object? actual,
        object? expected)
    {
        var op = _registry.GetRequired(opName);

        var result = op.Evaluate(actual, expected);

        Assert.False(result.IsMatch);
        Assert.Equal("TYPE_MISMATCH", result.FailureReason);
    }

    [Fact]
    public void NumericComparisons_ShouldHandleCrossNumericTypesAndSpecialFloatsSafely()
    {
        var eq = _registry.GetRequired("eq");
        var gt = _registry.GetRequired("gt");

        Assert.True(eq.Evaluate(18500, 18500m).IsMatch);
        Assert.True(eq.Evaluate(18500L, 18500.0).IsMatch);
        Assert.True(eq.Evaluate(null, null).IsMatch);
        Assert.False(eq.Evaluate(null, "TRY").IsMatch);

        var nanResult = gt.Evaluate(double.NaN, 10);
        Assert.False(nanResult.IsMatch);
        Assert.Equal("TYPE_MISMATCH", nanResult.FailureReason);

        var infResult = gt.Evaluate(double.PositiveInfinity, 10);
        Assert.False(infResult.IsMatch);
        Assert.Equal("TYPE_MISMATCH", infResult.FailureReason);
    }
}
```

### `tests/RuleEngine.Tests/Unit/Engine/ConditionEvaluatorTests.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Context;
using RuleEngine.Engine;
using Xunit;

namespace RuleEngine.Tests.Unit.Engine;

public sealed class ConditionEvaluatorTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0042",
        Amount: 18500m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "SeniorDeveloper",
        IsWeekend: false,
        HasReceipt: true
    );

    private readonly RuleEvaluator _evaluator = new();

    [Fact]
    public void AllCondition_ShouldFailAndExplainEachChild_WhenOneSubConditionFails()
    {
        var condition = new AllCondition(new ConditionNode[]
        {
            new LeafCondition("amount", "gt", 5000m),
            new LeafCondition("hasReceipt", "eq", false)
        });

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.False(trace.Matched);
        Assert.Equal("all", trace.NodeType);
        Assert.NotNull(trace.Children);
        Assert.Equal(2, trace.Children!.Count);
        Assert.True(trace.Children[0].Matched);
        Assert.False(trace.Children[1].Matched);
        Assert.Equal(
            "all -> [amount(18500) gt 5000: PASS, hasReceipt(true) eq false: FAIL]",
            trace.Summary);
    }

    [Fact]
    public void AnyCondition_ShouldPass_WhenAtLeastOneChildMatches()
    {
        var condition = new AnyCondition(new ConditionNode[]
        {
            new LeafCondition("isWeekend", "eq", true),
            new LeafCondition("department", "in", new[] { "Engineering", "Platform" })
        });

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.True(trace.Matched);
        Assert.Equal("any", trace.NodeType);
        Assert.Contains("isWeekend(false) eq true: FAIL", trace.Summary);
        Assert.Contains("department(Engineering) in [Engineering,Platform]: PASS", trace.Summary);
    }

    [Fact]
    public void NotCondition_ShouldInvertInnerResult()
    {
        var condition = new NotCondition(new LeafCondition("requesterRole", "eq", "VP"));

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.True(trace.Matched);
        Assert.Equal("not", trace.NodeType);
        Assert.Equal("not(requesterRole(SeniorDeveloper) eq VP: FAIL): PASS", trace.Summary);
    }

    [Fact]
    public void LeafCondition_ShouldFailSafelyWithFieldMissing_WhenFieldDoesNotExist()
    {
        var condition = new LeafCondition("nonExistentField", "eq", "X");

        var trace = _evaluator.EvaluateNode(condition, new ObjectRuleContext(SampleRequest));

        Assert.False(trace.Matched);
        Assert.Equal("FIELD_MISSING", trace.FailureReason);
        Assert.Contains("FIELD_MISSING", trace.Summary);
    }

    [Fact]
    public void EmptyCompositeCondition_ShouldFailSafely()
    {
        var emptyAll = _evaluator.EvaluateNode(new AllCondition(Array.Empty<ConditionNode>()), new ObjectRuleContext(SampleRequest));
        var emptyAny = _evaluator.EvaluateNode(new AnyCondition(Array.Empty<ConditionNode>()), new ObjectRuleContext(SampleRequest));

        Assert.False(emptyAll.Matched);
        Assert.Equal("EMPTY_COMPOSITE", emptyAll.FailureReason);
        Assert.False(emptyAny.Matched);
        Assert.Equal("EMPTY_COMPOSITE", emptyAny.FailureReason);
    }
}
```

### `tests/RuleEngine.Tests/Unit/Operators/CoreOperatorsTests.cs`

```csharp
using RuleEngine.Domain.Context;
using RuleEngine.Operators;
using Xunit;

namespace RuleEngine.Tests.Unit.Operators;

public sealed class CoreOperatorsTests
{
    private static readonly ExpenseRequest SampleRequest = new(
        RequestId: "EXP-2026-0042",
        Amount: 18500m,
        Currency: "TRY",
        Department: "Engineering",
        RequesterRole: "SeniorDeveloper",
        IsWeekend: false,
        HasReceipt: true
    );

    private readonly OperatorRegistry _registry = OperatorRegistry.CreateDefault();

    [Fact]
    public void Eq_ShouldPass_WhenValuesMatchWithSameOrNumericType()
    {
        var eq = _registry.GetRequired("eq");

        Assert.True(eq.Evaluate(SampleRequest.HasReceipt, true).IsMatch);
        Assert.True(eq.Evaluate(SampleRequest.Currency, "TRY").IsMatch);
        Assert.True(eq.Evaluate(SampleRequest.Amount, 18500).IsMatch);
        Assert.False(eq.Evaluate(SampleRequest.HasReceipt, false).IsMatch);
    }

    [Fact]
    public void Eq_ShouldFailWithTypeMismatch_WhenComparingStringAndNumber()
    {
        var eq = _registry.GetRequired("eq");

        var result = eq.Evaluate("18500", 18500);

        Assert.False(result.IsMatch);
        Assert.Equal("TYPE_MISMATCH", result.FailureReason);
    }

    [Fact]
    public void Gt_ShouldCompareNumericValuesStrictly_AndRejectNonNumericTypes()
    {
        var gt = _registry.GetRequired("gt");

        Assert.True(gt.Evaluate(SampleRequest.Amount, 10000).IsMatch);
        Assert.False(gt.Evaluate(SampleRequest.Amount, 18500).IsMatch);
        Assert.False(gt.Evaluate(SampleRequest.Amount, 20000).IsMatch);

        var mismatch = gt.Evaluate("100", 50);
        Assert.False(mismatch.IsMatch);
        Assert.Equal("TYPE_MISMATCH", mismatch.FailureReason);
    }

    [Fact]
    public void In_ShouldMatchElementInCollection_AndRejectStringAsCollection()
    {
        var inOp = _registry.GetRequired("in");
        var allowedDepartments = new[] { "Engineering", "Platform" };

        Assert.True(inOp.Evaluate(SampleRequest.Department, allowedDepartments).IsMatch);
        Assert.False(inOp.Evaluate("Finance", allowedDepartments).IsMatch);

        var stringAsCollection = inOp.Evaluate("E", "Engineering");
        Assert.False(stringAsCollection.IsMatch);
        Assert.Equal("TYPE_MISMATCH", stringAsCollection.FailureReason);
    }

    [Fact]
    public void Registry_ShouldResolveCaseInsensitively_AndThrowForUnknownOperator()
    {
        Assert.True(_registry.Contains("EQ"));
        Assert.True(_registry.Contains("gt"));
        Assert.True(_registry.Contains("IN"));

        Assert.Throws<KeyNotFoundException>(() => _registry.GetRequired("unknown_op"));
    }
}
```

### `tests/RuleEngine.Tests/Unit/Operators/ExtendedOperatorsTests.cs`

```csharp
using RuleEngine.Operators;
using RuleEngine.Operators.BuiltIns;
using RuleEngine.Parser;
using Xunit;

namespace RuleEngine.Tests.Unit.Operators;

public sealed class ExtendedOperatorsTests
{
    private readonly OperatorRegistry _registry = OperatorRegistry.CreateDefault();

    [Theory]
    [InlineData("neq", "TRY", "USD", true, null)]
    [InlineData("neq", "TRY", "TRY", false, null)]
    [InlineData("neq", "100", 100, false, "TYPE_MISMATCH")]
    [InlineData("gte", 100, 100, true, null)]
    [InlineData("gte", 101, 100, true, null)]
    [InlineData("gte", 99, 100, false, null)]
    [InlineData("lt", 99, 100, true, null)]
    [InlineData("lt", 100, 100, false, null)]
    [InlineData("lte", 100, 100, true, null)]
    [InlineData("lte", 101, 100, false, null)]
    [InlineData("contains", "SeniorDeveloper", "Developer", true, null)]
    [InlineData("contains", "SeniorDeveloper", "Manager", false, null)]
    [InlineData("contains", "SeniorDeveloper", 123, false, "TYPE_MISMATCH")]
    [InlineData("startsWith", "EXP-2026-0042", "EXP-2026", true, null)]
    [InlineData("startsWith", "EXP-2026-0042", "INV-", false, null)]
    [InlineData("startsWith", 2026, "20", false, "TYPE_MISMATCH")]
    [InlineData("regex", "EXP-2026-0042", "^EXP-\\d{4}-\\d{4}$", true, null)]
    [InlineData("regex", "INV-2026-0042", "^EXP-\\d{4}-\\d{4}$", false, null)]
    [InlineData("regex", "EXP-2026-0042", "[unclosed", false, "INVALID_REGEX")]
    public void BuiltInOperators_ShouldEvaluateParametricCasesCorrectly(
        string opName,
        object? actual,
        object? expected,
        bool expectedMatch,
        string? expectedFailureReason)
    {
        var op = _registry.GetRequired(opName);

        var result = op.Evaluate(actual, expected);

        Assert.Equal(expectedMatch, result.IsMatch);
        Assert.Equal(expectedFailureReason, result.FailureReason);
    }

    [Fact]
    public void Between_ShouldEvaluateInclusiveNumericRange_AndValidateBounds()
    {
        var between = _registry.GetRequired("between");

        Assert.True(between.Evaluate(5000m, new object[] { 5000, 10000 }).IsMatch);
        Assert.True(between.Evaluate(7500m, new object[] { 5000, 10000 }).IsMatch);
        Assert.True(between.Evaluate(10000m, new object[] { 5000, 10000 }).IsMatch);
        Assert.False(between.Evaluate(10001m, new object[] { 5000, 10000 }).IsMatch);

        var invalidRange = between.Evaluate(7500m, new object[] { 10000, 5000 });
        Assert.False(invalidRange.IsMatch);
        Assert.Equal("INVALID_RANGE", invalidRange.FailureReason);

        var badBounds = between.Evaluate(7500m, new object[] { 5000 });
        Assert.False(badBounds.IsMatch);
        Assert.Equal("TYPE_MISMATCH", badBounds.FailureReason);
    }

    [Fact]
    public void Contains_ShouldSupportCollectionMembershipAsWellAsStrings()
    {
        var contains = _registry.GetRequired("contains");
        var tags = new[] { "travel", "urgent", "client-facing" };

        Assert.True(contains.Evaluate(tags, "urgent").IsMatch);
        Assert.False(contains.Evaluate(tags, "internal").IsMatch);
    }

    [Fact]
    public void Regex_ShouldFailSafelyWithTimeout_OnCatastrophicBacktrackingInput()
    {
        var regex = new RegexOperator(TimeSpan.FromMilliseconds(20));
        var adversarialInput = new string('a', 35) + "!";

        var result = regex.Evaluate(adversarialInput, "^(a+)+$");

        Assert.False(result.IsMatch);
        Assert.Equal("REGEX_TIMEOUT", result.FailureReason);
    }

    [Fact]
    public void Validator_ShouldAcceptAllNewlyRegisteredBuiltInOperators()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-EXT",
              "name": "Genişletilmiş Operatörler",
              "priority": 10,
              "condition": {
                "all": [
                  { "field": "amount", "operator": "between", "value": [1000, 5000] },
                  { "field": "currency", "operator": "neq", "value": "BTC" },
                  { "field": "requestId", "operator": "startsWith", "value": "EXP-" },
                  { "field": "requestId", "operator": "regex", "value": "^EXP-\\d{4}-\\d{4}$" },
                  { "field": "requesterRole", "operator": "contains", "value": "Dev" }
                ]
              },
              "action": { "decision": "ALLOW", "reason": "Geçerli" }
            }
          ]
        }
        """;

        var parser = new JsonRuleParser();
        var ruleSet = parser.ParseAndValidate(json);

        Assert.Single(ruleSet.Rules);
    }
}
```

### `tests/RuleEngine.Tests/Unit/Parser/JsonRuleParserTests.cs`

```csharp
using RuleEngine.Domain.Context;
using RuleEngine.Domain.Rule;
using RuleEngine.Engine;
using RuleEngine.Parser;
using Xunit;

namespace RuleEngine.Tests.Unit.Parser;

public sealed class JsonRuleParserTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly RuleEvaluator _evaluator = new();

    [Fact]
    public void Parse_ShouldLoadFixtureAndEvaluateAgainstSampleExpenseRequest()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        var json = File.ReadAllText(fixturePath);

        var ruleSet = _parser.Parse(json);

        Assert.Equal("1.0", ruleSet.Version);
        Assert.Equal(ConflictPolicy.DenyOverrides, ruleSet.ConflictPolicy);
        Assert.Equal(2, ruleSet.Rules.Count);
        Assert.Equal("R-001", ruleSet.Rules[0].Id);
        Assert.Equal(RuleDecision.Deny, ruleSet.Rules[0].Action.Decision);
        Assert.Equal("R-002", ruleSet.Rules[1].Id);
        Assert.Equal(RuleDecision.RequireApproval, ruleSet.Rules[1].Action.Decision);
        Assert.Equal("EngineeringManager", ruleSet.Rules[1].Action.ApproverRole);

        var request = new ExpenseRequest(
            RequestId: "EXP-2026-0042",
            Amount: 18500m,
            Currency: "TRY",
            Department: "Engineering",
            RequesterRole: "SeniorDeveloper",
            IsWeekend: false,
            HasReceipt: true
        );

        var traces = _evaluator.EvaluateRules(ruleSet, new ObjectRuleContext(request));

        Assert.Equal(2, traces.Count);
        Assert.False(traces[0].Matched);
        Assert.Equal("R-001", traces[0].RuleId);
        Assert.Contains("hasReceipt(true) eq false: FAIL", traces[0].Details);

        Assert.True(traces[1].Matched);
        Assert.Equal("R-002", traces[1].RuleId);
        Assert.Contains("department(Engineering) in [Engineering,Platform]: PASS", traces[1].Details);
        Assert.Contains("amount(18500) gt 10000: PASS", traces[1].Details);
        Assert.Contains("not(requesterRole(SeniorDeveloper) eq VP: FAIL): PASS", traces[1].Details);
    }

    [Fact]
    public void Parse_ShouldThrowRuleParseException_WhenJsonIsInvalid()
    {
        Assert.Throws<RuleParseException>(() => _parser.Parse("{ invalid json"));
    }

    [Fact]
    public void Parse_ShouldThrowRuleParseException_WhenConditionIsAmbiguous()
    {
        const string ambiguousJson = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-BAD",
              "name": "Bozuk Kural",
              "priority": 10,
              "condition": {
                "all": [],
                "any": []
              },
              "action": {
                "decision": "DENY",
                "reason": "Test"
              }
            }
          ]
        }
        """;

        Assert.Throws<RuleParseException>(() => _parser.Parse(ambiguousJson));
    }
}
```

### `tests/RuleEngine.Tests/Unit/Parser/RuleSetValidatorTests.cs`

```csharp
using RuleEngine.Domain.Ast;
using RuleEngine.Domain.Rule;
using RuleEngine.Parser;
using Xunit;

namespace RuleEngine.Tests.Unit.Parser;

public sealed class RuleSetValidatorTests
{
    private readonly JsonRuleParser _parser = new();
    private readonly RuleSetValidator _validator = new();

    [Fact]
    public void ParseAndValidate_ShouldPass_ForValidSampleFixture()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "expense-rules-v1.json");
        var json = File.ReadAllText(fixturePath);

        var ruleSet = _parser.ParseAndValidate(json);

        Assert.Equal(2, ruleSet.Rules.Count);
    }

    [Fact]
    public void Validate_ShouldRejectUnknownOperator()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-UNKNOWN",
              "name": "Bilinmeyen Operatör",
              "priority": 10,
              "condition": { "field": "amount", "operator": "magic_op", "value": 100 },
              "action": { "decision": "DENY", "reason": "Test" }
            }
          ]
        }
        """;

        var ex = Assert.Throws<RuleValidationException>(() => _parser.ParseAndValidate(json));

        Assert.Contains(ex.Errors, e => e.Code == "UNKNOWN_OPERATOR" && e.Path == "rules[0].condition.operator");
    }

    [Fact]
    public void Validate_ShouldRejectEmptyAllAndAnyBlocks()
    {
        const string json = """
        {
          "version": "1.0",
          "rules": [
            {
              "id": "R-EMPTY-ALL",
              "name": "Boş All",
              "priority": 10,
              "condition": { "all": [] },
              "action": { "decision": "DENY", "reason": "Test" }
            },
            {
              "id": "R-EMPTY-ANY",
              "name": "Boş Any",
              "priority": 5,
              "condition": { "any": [] },
              "action": { "decision": "DENY", "reason": "Test" }
            }
          ]
        }
        """;

        var ex = Assert.Throws<RuleValidationException>(() => _parser.ParseAndValidate(json));

        Assert.Equal(2, ex.Errors.Count);
        Assert.All(ex.Errors, e => Assert.Equal("EMPTY_COMPOSITE", e.Code));
    }

    [Fact]
    public void Validate_ShouldRejectNestingExceedingMaxDepth()
    {
        // Depth 11: 10 adet iç içe NotCondition + 1 adet LeafCondition
        ConditionNode node = new LeafCondition("amount", "gt", 100m);
        for (var i = 0; i < 10; i++)
        {
            node = new NotCondition(node);
        }

        var rule = new RuleDefinition("R-DEEP", "Derin Kural", 10, node, new RuleAction(RuleDecision.Deny, "Deep"));
        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { rule });

        var errors = _validator.Validate(ruleSet);

        Assert.Contains(errors, e => e.Code == "MAX_DEPTH_EXCEEDED");
    }

    [Fact]
    public void Validate_ShouldRejectRuleExceedingMaxNodes()
    {
        var children = Enumerable.Range(0, 6)
            .Select(i => (ConditionNode)new LeafCondition("amount", "gt", i))
            .ToArray();

        var rule = new RuleDefinition(
            "R-WIDE",
            "Çok Düğümlü Kural",
            10,
            new AllCondition(children),
            new RuleAction(RuleDecision.Deny, "Wide"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { rule });
        var strictValidator = new RuleSetValidator(options: new RuleValidationOptions(MaxDepth: 10, MaxNodesPerRule: 5));

        var errors = strictValidator.Validate(ruleSet);

        Assert.Single(errors);
        Assert.Equal("MAX_NODES_EXCEEDED", errors[0].Code);
    }

    [Fact]
    public void Validate_ShouldRejectDuplicateRuleIdsAndMissingApproverRole()
    {
        var r1 = new RuleDefinition(
            "R-DUP",
            "İlk Kural",
            10,
            new LeafCondition("amount", "gt", 100m),
            new RuleAction(RuleDecision.RequireApproval, "Onay gerekli", ApproverRole: null));

        var r2 = new RuleDefinition(
            "r-dup",
            "Yinelenen ID",
            5,
            new LeafCondition("amount", "gt", 200m),
            new RuleAction(RuleDecision.Deny, "Ret"));

        var ruleSet = new RuleSet("1.0", ConflictPolicy.DenyOverrides, new[] { r1, r2 });

        var errors = _validator.Validate(ruleSet);

        Assert.Contains(errors, e => e.Code == "MISSING_APPROVER_ROLE");
        Assert.Contains(errors, e => e.Code == "DUPLICATE_RULE_ID");
    }
}
```

