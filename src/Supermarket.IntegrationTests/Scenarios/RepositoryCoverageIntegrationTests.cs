using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Models;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.IntegrationTests.Fixtures;

namespace Supermarket.IntegrationTests.Scenarios;

[Collection(PostgresCollection.Name)]
public sealed class RepositoryCoverageIntegrationTests
{
    private readonly PostgresDockerFixture _fixture;

    public RepositoryCoverageIntegrationTests(PostgresDockerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddressRepository_ShouldPersistUpdateDeleteAndLoadByUser()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.ResetRedisAsync();
        await using var dbContext = _fixture.CreateDbContext();

        var userRepository = new UserRepository(dbContext);
        var addressRepository = new AddressRepository(dbContext);

        var user = await userRepository.AddAsync(CreateUser("address-user@example.com", "address-user"));

        var created = await addressRepository.AddAsync(
            new Address
            {
                UserId = user.Id,
                City = "Москва",
                Street = "Ленина",
                House = "10",
                Apartment = "5",
                PostalCode = "101000"
            });

        var byId = await addressRepository.GetByIdAsync(created.Id);
        var byUser = await addressRepository.GetByUserIdAsync(user.Id);

        Assert.NotNull(byId);
        Assert.Single(byUser);
        Assert.Equal("Москва", byId!.City);

        await addressRepository.UpdateAsync(
            new Address
            {
                Id = created.Id,
                UserId = user.Id,
                City = "Санкт-Петербург",
                Street = "Невский",
                House = "15",
                Apartment = "20",
                PostalCode = "190000"
            });

        var updated = await addressRepository.GetByIdAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Санкт-Петербург", updated!.City);

        await addressRepository.DeleteAsync(created.Id);

        Assert.Null(await addressRepository.GetByIdAsync(created.Id));
        Assert.Empty(await addressRepository.GetByUserIdAsync(user.Id));
    }

    [Fact]
    public async Task ProductRepository_ShouldPersistFilterAndDeleteProducts()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.ResetRedisAsync();
        await using var dbContext = _fixture.CreateDbContext();

        var categoryRepository = new CategoryRepository(dbContext);
        var productRepository = new ProductRepository(dbContext);

        var milk = await categoryRepository.AddAsync(new Category { Name = "Молочное" });
        var bakery = await categoryRepository.AddAsync(new Category { Name = "Выпечка" });

        var first = await productRepository.AddAsync(
            new Product
            {
                CategoryId = milk.Id,
                Name = "Молоко",
                Price = 100m,
                Units = "шт",
                Discount = 0m
            });

        var second = await productRepository.AddAsync(
            new Product
            {
                CategoryId = bakery.Id,
                Name = "Батон",
                Price = 55m,
                Units = "шт",
                Discount = 5m
            });

        var all = await productRepository.GetProductsAsync();
        var milkProducts = await productRepository.GetProductsByCategoryAsync(milk.Id);
        var selected = await productRepository.GetByIdsAsync([first.Id, second.Id]);

        Assert.Equal(2, all.Count);
        Assert.Single(milkProducts);
        Assert.Equal(2, selected.Count);

        await productRepository.DeleteAsync(second.Id);

        Assert.Null(await productRepository.GetByIdAsync(second.Id));
        Assert.Single(await productRepository.GetProductsAsync());
    }

    [Fact]
    public async Task StoreProductRepository_ShouldPersistAndAdjustQuantities()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.ResetRedisAsync();
        await using var dbContext = _fixture.CreateDbContext();

        var categoryRepository = new CategoryRepository(dbContext);
        var productRepository = new ProductRepository(dbContext);
        var storeRepository = new StoreRepository(dbContext);
        var storeProductRepository = new StoreProductRepository(dbContext);

        var category = await categoryRepository.AddAsync(new Category { Name = "Напитки" });
        var product = await productRepository.AddAsync(
            new Product
            {
                CategoryId = category.Id,
                Name = "Сок",
                Price = 120m,
                Units = "шт",
                Discount = 0m
            });

        var store = await storeRepository.AddAsync(
            new Store
            {
                Address = "ул. Пушкина, 1",
                Area = 150m,
                PhoneNumber = "+79990000002"
            });

        await storeProductRepository.AddAsync(
            new StoreProduct
            {
                StoreId = store.Id,
                ProductId = product.Id,
                Quantity = 10
            });

        var created = await storeProductRepository.GetStoreProductAsync(store.Id, product.Id);
        Assert.NotNull(created);
        Assert.Equal(10, created!.Quantity);

        await storeProductRepository.DecreaseQuantitiesAsync(
            store.Id,
            [new ProductQuantityRequest(product.Id, 3)]);

        var decreased = await storeProductRepository.GetStoreProductAsync(store.Id, product.Id);
        Assert.NotNull(decreased);
        Assert.Equal(7, decreased!.Quantity);

        await storeProductRepository.IncreaseQuantitiesAsync(
            store.Id,
            [new ProductQuantityRequest(product.Id, 5)]);

        var increased = await storeProductRepository.GetStoreProductAsync(store.Id, product.Id);
        var byStore = await storeProductRepository.GetProductsByStoreAsync(store.Id);
        var byProduct = await storeProductRepository.GetStoresByProductAsync(product.Id);

        Assert.NotNull(increased);
        Assert.Equal(12, increased!.Quantity);
        Assert.Single(byStore);
        Assert.Single(byProduct);

        await storeProductRepository.DeleteAsync(store.Id, product.Id);

        Assert.Null(await storeProductRepository.GetStoreProductAsync(store.Id, product.Id));
    }

    [Fact]
    public async Task ReviewRepository_ShouldPersistUpdateDeleteAndQueryByProduct()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.ResetRedisAsync();
        await using var dbContext = _fixture.CreateDbContext();

        var userRepository = new UserRepository(dbContext);
        var categoryRepository = new CategoryRepository(dbContext);
        var productRepository = new ProductRepository(dbContext);
        var reviewRepository = new ReviewRepository(dbContext);

        var user = await userRepository.AddAsync(CreateUser("review-user@example.com", "review-user"));
        var category = await categoryRepository.AddAsync(new Category { Name = "Сладости" });
        var product = await productRepository.AddAsync(
            new Product
            {
                CategoryId = category.Id,
                Name = "Шоколад",
                Price = 180m,
                Units = "шт",
                Discount = 0m
            });

        var created = await reviewRepository.AddAsync(
            new Review
            {
                UserId = user.Id,
                ProductId = product.Id,
                Text = "Отлично",
                Rating = 5,
                CreatedAtUtc = new DateTime(2026, 4, 29, 9, 0, 0, DateTimeKind.Utc)
            });

        Assert.NotNull(await reviewRepository.GetByIdAsync(created.Id));
        Assert.Single(await reviewRepository.GetByProductIdAsync(product.Id));
        Assert.NotNull(await reviewRepository.GetByUserAndProductAsync(user.Id, product.Id));

        await reviewRepository.UpdateAsync(
            new Review
            {
                Id = created.Id,
                UserId = user.Id,
                ProductId = product.Id,
                Text = "Нормально",
                Rating = 4,
                CreatedAtUtc = created.CreatedAtUtc
            });

        var updated = await reviewRepository.GetByIdAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Нормально", updated!.Text);
        Assert.Equal(4, updated.Rating);

        await reviewRepository.DeleteAsync(created.Id);

        Assert.Null(await reviewRepository.GetByIdAsync(created.Id));
        Assert.Empty(await reviewRepository.GetByProductIdAsync(product.Id));
    }

    private static User CreateUser(string email, string login) =>
        new()
        {
            CreatedAtUtc = new DateTime(2026, 4, 29, 8, 0, 0, DateTimeKind.Utc),
            FullName = "Тестовый пользователь",
            Email = email,
            Login = login,
            PasswordHash = "hash",
            Role = UserRole.User,
            Phone = "+79990000000"
        };
}
