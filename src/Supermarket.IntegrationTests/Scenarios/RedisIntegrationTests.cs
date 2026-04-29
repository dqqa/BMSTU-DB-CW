using StackExchange.Redis;
using Supermarket.Domain.Entities;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.IntegrationTests.Fixtures;

namespace Supermarket.IntegrationTests.Scenarios;

[Collection(PostgresCollection.Name)]
public sealed class RedisIntegrationTests
{
    private readonly PostgresDockerFixture _fixture;

    public RedisIntegrationTests(PostgresDockerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RedisCacheRepository_ShouldSetGetAndRemoveValue()
    {
        await _fixture.ResetRedisAsync();
        using var connection = await _fixture.CreateRedisConnectionAsync();
        var repository = new RedisCacheRepository(connection);

        await repository.SetAsync("integration:test:key", new CachePayload("milk", 10), TimeSpan.FromMinutes(5));
        var saved = await repository.GetAsync<CachePayload>("integration:test:key");

        Assert.NotNull(saved);
        Assert.Equal("milk", saved!.Name);
        Assert.Equal(10, saved.Quantity);

        await repository.RemoveAsync("integration:test:key");

        Assert.Null(await repository.GetAsync<CachePayload>("integration:test:key"));
    }

    [Fact]
    public async Task CachedProductRepository_ShouldPopulateRedisAndInvalidateAfterUpdate()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.ResetRedisAsync();
        await using var dbContext = _fixture.CreateDbContext();
        using var connection = await _fixture.CreateRedisConnectionAsync();

        var categoryRepository = new CategoryRepository(dbContext);
        var innerProductRepository = new ProductRepository(dbContext);
        var cacheRepository = new RedisCacheRepository(connection);
        var cachedProductRepository = new CachedProductRepository(innerProductRepository, cacheRepository);
        var redisDb = connection.GetDatabase();

        var category = await categoryRepository.AddAsync(new Category { Name = "Кэшируемое" });
        var product = await innerProductRepository.AddAsync(
            new Product
            {
                CategoryId = category.Id,
                Name = "Йогурт",
                Price = 130m,
                Units = "шт",
                Discount = 0m
            });

        var loaded = await cachedProductRepository.GetByIdAsync(product.Id);
        Assert.NotNull(loaded);

        var cachedPayload = await redisDb.StringGetAsync($"products:id:{product.Id}");
        Assert.True(cachedPayload.HasValue);

        await cachedProductRepository.UpdateAsync(
            new Product
            {
                Id = product.Id,
                CategoryId = category.Id,
                Name = "Йогурт обновлённый",
                Price = 150m,
                Units = "шт",
                Discount = 0m
            });

        var removedPayload = await redisDb.StringGetAsync($"products:id:{product.Id}");
        Assert.False(removedPayload.HasValue);

        var reloaded = await cachedProductRepository.GetByIdAsync(product.Id);
        Assert.NotNull(reloaded);
        Assert.Equal("Йогурт обновлённый", reloaded!.Name);
    }

    private sealed record CachePayload(string Name, int Quantity);
}
