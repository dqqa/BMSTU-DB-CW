using System.Globalization;
using System.Text;

namespace Supermarket.Benchmarks;

public static class BenchmarkReportWriter
{
    public static async Task WriteAsync(
        string outputDirectory,
        CatalogBenchmarkResult result,
        CancellationToken cancellationToken)
    {
        var runDirectory = Path.Combine(outputDirectory, result.RunLabel);
        Directory.CreateDirectory(runDirectory);

        var samplesPath = Path.Combine(runDirectory, "catalog_benchmark_samples.csv");
        var summaryPath = Path.Combine(runDirectory, "catalog_benchmark_summary.csv");

        await File.WriteAllTextAsync(samplesPath, BuildSamplesCsv(result.Samples), Encoding.UTF8, cancellationToken);
        await File.WriteAllTextAsync(summaryPath, BuildSummaryCsv(result.Summaries), Encoding.UTF8, cancellationToken);
    }

    private static string BuildSamplesCsv(IEnumerable<CatalogBenchmarkSample> samples)
    {
        var builder = new StringBuilder();
        builder.AppendLine("mode,iteration,product_count,returned_items,elapsed_ms");

        foreach (var sample in samples)
        {
            builder.Append(sample.Mode).Append(',')
                .Append(sample.Iteration).Append(',')
                .Append(sample.ProductCount).Append(',')
                .Append(sample.ReturnedItems).Append(',')
                .Append(sample.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture))
                .AppendLine();
        }

        return builder.ToString();
    }

    private static string BuildSummaryCsv(IEnumerable<CatalogBenchmarkSummary> summaries)
    {
        var builder = new StringBuilder();
        builder.AppendLine("mode,product_count,measured_iterations,min_ms,q1_ms,median_ms,q3_ms,max_ms");

        foreach (var summary in summaries)
        {
            builder.Append(summary.Mode).Append(',')
                .Append(summary.ProductCount).Append(',')
                .Append(summary.MeasuredIterations).Append(',')
                .Append(summary.MinMilliseconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(summary.LowerQuartileMilliseconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(summary.MedianMilliseconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(summary.UpperQuartileMilliseconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(summary.MaxMilliseconds.ToString(CultureInfo.InvariantCulture))
                .AppendLine();
        }

        return builder.ToString();
    }
}
