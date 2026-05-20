namespace Supermarket.Benchmarks;

public enum CatalogBenchmarkMode
{
    NoCache = 0,
    CacheWarm = 1
}

public sealed record CatalogBenchmarkSample(
    CatalogBenchmarkMode Mode,
    int Iteration,
    int ProductCount,
    int ReturnedItems,
    decimal ElapsedMilliseconds);

public sealed record CatalogBenchmarkSummary(
    CatalogBenchmarkMode Mode,
    int ProductCount,
    int MeasuredIterations,
    decimal MinMilliseconds,
    decimal LowerQuartileMilliseconds,
    decimal MedianMilliseconds,
    decimal UpperQuartileMilliseconds,
    decimal MaxMilliseconds);

public sealed record CatalogBenchmarkResult(
    string RunLabel,
    int ProductCount,
    IReadOnlyCollection<CatalogBenchmarkSample> Samples,
    IReadOnlyCollection<CatalogBenchmarkSummary> Summaries);
