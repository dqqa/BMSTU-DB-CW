using Microsoft.EntityFrameworkCore;
using Npgsql;
using Supermarket.Infrastructure.DataAccess;

namespace Supermarket.IntegrationTests.Fixtures;

public sealed class PostgresDockerFixture : IAsyncLifetime
{
    private const string ConnectionString =
        "Host=127.0.0.1;Port=55432;Database=supermarket_integration;Username=supermarket;Password=supermarket";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(2);

    public string DbConnectionString => ConnectionString;

    public async Task InitializeAsync()
    {
        await WaitForDatabaseAsync();
        await ResetDatabaseAsync();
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
}
