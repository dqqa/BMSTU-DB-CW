using System.Diagnostics;
using StackExchange.Redis;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Repositories;
using Supermarket.Domain.Services;

namespace Supermarket.Benchmarks;

public sealed class CatalogBenchmarkRunner
{
    private readonly BenchmarkOptions _options;
    private readonly IProductRepository _productRepository;
    private readonly IConnectionMultiplexer _redis;
    private readonly TimeProvider _timeProvider;

    public CatalogBenchmarkRunner(
        BenchmarkOptions options,
        IProductRepository productRepository,
        IConnectionMultiplexer redis,
        TimeProvider timeProvider)
    {
        _options = options;
        _productRepository = productRepository;
        _redis = redis;
        _timeProvider = timeProvider;
    }

    public async Task<CatalogBenchmarkResult> RunAsync(
        CatalogBenchmarkMode mode,
        CancellationToken cancellationToken)
    {
        _options.Validate();

        var products = await _productRepository.GetProductsAsync(cancellationToken);
        var productCount = products.Count;
        var samples = new List<CatalogBenchmarkSample>(_options.MeasuredIterations);

        await ResetCatalogCacheAsync(cancellationToken);

        if (mode == CatalogBenchmarkMode.CacheWarm)
        {
            await WarmupAsync(cancellationToken);
        }

        for (var iteration = 1; iteration <= _options.MeasuredIterations; iteration++)
        {
            var sample = await MeasureOnceAsync(mode, iteration, productCount, cancellationToken);
            samples.Add(sample);
        }

        var summaries = new[] { BuildSummary(mode, productCount, samples) };

        return new CatalogBenchmarkResult(
            BuildRunLabel(productCount),
            productCount,
            samples,
            summaries);
    }

    private async Task WarmupAsync(CancellationToken cancellationToken)
    {
        for (var iteration = 0; iteration < _options.WarmupIterations; iteration++)
        {
            _ = await ExecuteCatalogQueryAsync(cancellationToken);
        }
    }

    private async Task<CatalogBenchmarkSample> MeasureOnceAsync(
        CatalogBenchmarkMode mode,
        int iteration,
        int productCount,
        CancellationToken cancellationToken)
    {
        var startedAt = _timeProvider.GetTimestamp();
        var products = await ExecuteCatalogQueryAsync(cancellationToken);
        var elapsed = _timeProvider.GetElapsedTime(startedAt);

        return new CatalogBenchmarkSample(
            mode,
            iteration,
            productCount,
            products.Count,
            Convert.ToDecimal(elapsed.TotalMilliseconds));
    }

    private Task<IReadOnlyCollection<Product>> ExecuteCatalogQueryAsync(CancellationToken cancellationToken) =>
        _productRepository.GetProductsAsync(cancellationToken);

    private async Task ResetCatalogCacheAsync(CancellationToken cancellationToken)
    {
        foreach (var endpoint in _redis.GetEndPoints())
        {
            var server = _redis.GetServer(endpoint);
            if (!server.IsConnected)
            {
                continue;
            }

            var keys = server.Keys(pattern: _options.CacheKeyPattern).ToArray();
            if (keys.Length == 0)
            {
                continue;
            }

            var database = _redis.GetDatabase();
            foreach (var key in keys)
            {
                await database.KeyDeleteAsync(key);
            }
        }
    }

    private CatalogBenchmarkSummary BuildSummary(
        CatalogBenchmarkMode mode,
        int productCount,
        IReadOnlyCollection<CatalogBenchmarkSample> samples)
    {
        var ordered = samples.Select(x => x.ElapsedMilliseconds).OrderBy(x => x).ToArray();
        return new CatalogBenchmarkSummary(
            mode,
            productCount,
            samples.Count,
            ordered.First(),
            Percentile(ordered, 0.25m),
            Percentile(ordered, 0.50m),
            Percentile(ordered, 0.75m),
            ordered.Last());
    }

    private static decimal Percentile(IReadOnlyList<decimal> ordered, decimal percentile)
    {
        if (ordered.Count == 0)
        {
            return 0m;
        }

        if (ordered.Count == 1)
        {
            return ordered[0];
        }

        var position = (ordered.Count - 1) * percentile;
        var leftIndex = (int)Math.Floor(position);
        var rightIndex = (int)Math.Ceiling(position);

        if (leftIndex == rightIndex)
        {
            return ordered[leftIndex];
        }

        var fraction = position - leftIndex;
        return ordered[leftIndex] + (ordered[rightIndex] - ordered[leftIndex]) * fraction;
    }

    private string BuildRunLabel(int productCount) =>
        $"products_{productCount}_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
}
