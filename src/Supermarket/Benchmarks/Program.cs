using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.Benchmarks;
using Supermarket.Infrastructure.DependencyInjection;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddEnvironmentVariables(prefix: "SUPERMARKET_BENCH_")
    .Build();

var options = configuration.GetSection(BenchmarkOptions.SectionName).Get<BenchmarkOptions>() ?? new BenchmarkOptions();
options.Validate();

var outputDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, options.OutputDirectory));
Directory.CreateDirectory(outputDirectory);

using var noCacheProvider = BuildServiceProvider(configuration, options, useCache: false);
using var cacheProvider = BuildServiceProvider(configuration, options, useCache: true);

using var noCacheScope = noCacheProvider.CreateScope();
using var cacheScope = cacheProvider.CreateScope();

var noCacheRunner = noCacheScope.ServiceProvider.GetRequiredService<CatalogBenchmarkRunner>();
var cacheRunner = cacheScope.ServiceProvider.GetRequiredService<CatalogBenchmarkRunner>();

var noCacheResult = await noCacheRunner.RunAsync(CatalogBenchmarkMode.NoCache, CancellationToken.None);
var cacheResult = await cacheRunner.RunAsync(CatalogBenchmarkMode.CacheWarm, CancellationToken.None);

var results = new CatalogBenchmarkResult(
    noCacheResult.RunLabel,
    noCacheResult.ProductCount,
    noCacheResult.Samples.Concat(cacheResult.Samples).OrderBy(x => x.Mode).ThenBy(x => x.Iteration).ToArray(),
    noCacheResult.Summaries.Concat(cacheResult.Summaries).OrderBy(x => x.Mode).ToArray());

await BenchmarkReportWriter.WriteAsync(outputDirectory, results, CancellationToken.None);

Console.WriteLine($"Benchmark finished. Samples: {results.Samples.Count}, products={results.ProductCount}.");
Console.WriteLine($"Run label: {results.RunLabel}");
Console.WriteLine($"Raw samples: {Path.Combine(outputDirectory, results.RunLabel, "catalog_benchmark_samples.csv")}");
Console.WriteLine($"Summary: {Path.Combine(outputDirectory, results.RunLabel, "catalog_benchmark_summary.csv")}");

static ServiceProvider BuildServiceProvider(
    IConfiguration configuration,
    BenchmarkOptions options,
    bool useCache)
{
    var services = new ServiceCollection();
    services.AddSingleton(TimeProvider.System);
    services.AddSingleton(options);
    services.AddSupermarketApplication(configuration);

    if (!useCache)
    {
        services.AddScoped<IProductRepository>(serviceProvider =>
            serviceProvider.GetRequiredService<ProductRepository>());
    }

    services.AddScoped<CatalogBenchmarkRunner>();
    return services.BuildServiceProvider(validateScopes: true);
}
