namespace Supermarket.Benchmarks;

public sealed class BenchmarkOptions
{
    public const string SectionName = "Benchmark";

    public int WarmupIterations { get; set; } = 3;

    public int MeasuredIterations { get; set; } = 30;

    public string OutputDirectory { get; set; } = "artifacts/benchmarks";

    public string CacheKeyPattern { get; set; } = "products*";

    public void Validate()
    {
        if (WarmupIterations < 0)
        {
            throw new InvalidOperationException("Benchmark:WarmupIterations must be non-negative.");
        }

        if (MeasuredIterations <= 0)
        {
            throw new InvalidOperationException("Benchmark:MeasuredIterations must be greater than zero.");
        }
    }
}
