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
