using Microsoft.EntityFrameworkCore;
using Npgsql;
using StackExchange.Redis;
using Supermarket.Infrastructure.DataAccess;

namespace Supermarket.IntegrationTests.Fixtures;

public sealed class PostgresDockerFixture : IAsyncLifetime
{
    private const string ConnectionString =
        "Host=127.0.0.1;Port=55432;Database=supermarket_integration;Username=supermarket;Password=supermarket";
    private const string RedisConnectionString = "127.0.0.1:63890";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(2);

    public string DbConnectionString => ConnectionString;

    public string RedisEndpoint => RedisConnectionString;

    public async Task InitializeAsync()
    {
        await WaitForDatabaseAsync();
        await WaitForRedisAsync();
        await ResetDatabaseAsync();
        await ResetRedisAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public SupermarketDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SupermarketDbContext>()
            .UseNpgsql(DbConnectionString)
            .Options;

        return new SupermarketDbContext(options);
    }

    public async Task ResetDatabaseAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public async Task<IConnectionMultiplexer> CreateRedisConnectionAsync() =>
        await ConnectionMultiplexer.ConnectAsync(CreateRedisConfigurationOptions());

    public async Task ResetRedisAsync()
    {
        using var connection = await CreateRedisConnectionAsync();
        await connection.GetDatabase().ExecuteAsync("FLUSHDB");
    }

    private static async Task WaitForDatabaseAsync()
    {
        var startedAtUtc = DateTime.UtcNow;
        Exception? lastException = null;

        while (DateTime.UtcNow - startedAtUtc < StartupTimeout)
        {
            try
            {
                await using var connection = new NpgsqlConnection(ConnectionString);
                await connection.OpenAsync();
                await using var command = new NpgsqlCommand("select 1", connection);
                await command.ExecuteScalarAsync();
                return;
            }
            catch (Exception exception)
            {
                lastException = exception;
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        throw new TimeoutException(
            "Не удалось подключиться к PostgreSQL для интеграционных тестов. Сначала запустите `make db-test-up`.",
            lastException);
    }

    private static async Task WaitForRedisAsync()
    {
        var startedAtUtc = DateTime.UtcNow;
        Exception? lastException = null;

        while (DateTime.UtcNow - startedAtUtc < StartupTimeout)
        {
            try
            {
                using var connection = await ConnectionMultiplexer.ConnectAsync(CreateRedisConfigurationOptions());
                await connection.GetDatabase().PingAsync();
                return;
            }
            catch (Exception exception)
            {
                lastException = exception;
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        throw new TimeoutException(
            "Не удалось подключиться к Redis для интеграционных тестов. Сначала запустите `make db-test-up`.",
            lastException);
    }

    private static ConfigurationOptions CreateRedisConfigurationOptions() =>
        new()
        {
            EndPoints = { RedisConnectionString },
            AllowAdmin = true
        };
}
