using Supermarket.Domain.Entities;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.IntegrationTests.Fixtures;

namespace Supermarket.IntegrationTests.Scenarios;

[Collection(PostgresCollection.Name)]
public sealed class CatalogRepositoryIntegrationTests
{
    private readonly PostgresDockerFixture _fixture;

    public CatalogRepositoryIntegrationTests(PostgresDockerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CategoryRepository_ShouldPersistUpdateDeleteAndLoadCategory()
    {
        await _fixture.ResetDatabaseAsync();
        await using var dbContext = _fixture.CreateDbContext();
        var repository = new CategoryRepository(dbContext);

        var created = await repository.AddAsync(
            new Category
            {
                Name = "Фрукты"
            });

        Assert.True(created.Id > 0);

        await repository.UpdateAsync(
            new Category
            {
                Id = created.Id,
                Name = "Овощи"
            });

        var updated = await repository.GetByIdAsync(created.Id);
        var categories = await repository.GetCategoriesAsync();

        Assert.NotNull(updated);
        Assert.Equal("Овощи", updated!.Name);
        Assert.Single(categories);

        await repository.DeleteAsync(created.Id);

        var deleted = await repository.GetByIdAsync(created.Id);
        var remaining = await repository.GetCategoriesAsync();

        Assert.Null(deleted);
        Assert.Empty(remaining);
    }
}
