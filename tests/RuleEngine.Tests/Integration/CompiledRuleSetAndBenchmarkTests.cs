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
