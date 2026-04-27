using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.IntegrationTests.Fixtures;

namespace Supermarket.IntegrationTests.Scenarios;

[Collection(PostgresCollection.Name)]
public sealed class CartRepositoryIntegrationTests
{
    private readonly PostgresDockerFixture _fixture;

    public CartRepositoryIntegrationTests(PostgresDockerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveAsync_ShouldSynchronizeCartAggregateWithItems()
    {
        await _fixture.ResetDatabaseAsync();
        await using var dbContext = _fixture.CreateDbContext();

        var userRepository = new UserRepository(dbContext);
        var categoryRepository = new CategoryRepository(dbContext);
        var productRepository = new ProductRepository(dbContext);
        var cartRepository = new CartRepository(dbContext);
        var cartItemRepository = new CartItemRepository(dbContext);

        var user = await userRepository.AddAsync(
            new User
            {
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                FullName = "Мария Смирнова",
                Email = "smirnova@example.com",
                Login = "smirnova",
                PasswordHash = "hash-1",
                Role = UserRole.User
            });

        var category = await categoryRepository.AddAsync(new Category { Name = "Молочные продукты" });

        var firstProduct = await productRepository.AddAsync(
            new Product
            {
                CategoryId = category.Id,
                Name = "Молоко",
                Price = 99.90m,
                Units = "шт",
                Discount = 0m
            });

        var secondProduct = await productRepository.AddAsync(
            new Product
            {
                CategoryId = category.Id,
                Name = "Сыр",
                Price = 199.90m,
                Units = "шт",
                Discount = 10m
            });

        await cartRepository.SaveAsync(
            new Cart
            {
                UserId = user.Id,
                CreatedAtUtc = new DateTime(2026, 4, 27, 11, 0, 0, DateTimeKind.Utc),
                Items =
                [
                    new CartItem { ProductId = firstProduct.Id, Quantity = 2 },
                    new CartItem { ProductId = secondProduct.Id, Quantity = 1 }
                ]
            });

        var createdCart = await cartRepository.GetByUserIdAsync(user.Id);

        Assert.NotNull(createdCart);
        Assert.Equal(2, createdCart!.Items.Count);
        Assert.Contains(createdCart.Items, x => x.ProductId == firstProduct.Id && x.Quantity == 2);
        Assert.Contains(createdCart.Items, x => x.ProductId == secondProduct.Id && x.Quantity == 1);

        await cartRepository.SaveAsync(
            new Cart
            {
                Id = createdCart.Id,
                UserId = user.Id,
                CreatedAtUtc = createdCart.CreatedAtUtc,
                Items =
                [
                    new CartItem { ProductId = secondProduct.Id, Quantity = 4 }
                ]
            });

        var updatedCart = await cartRepository.GetByUserIdAsync(user.Id);
        var storedItems = await cartItemRepository.GetByCartIdAsync(createdCart.Id);

        Assert.NotNull(updatedCart);
        Assert.Single(updatedCart!.Items);
        Assert.Single(storedItems);
        Assert.Equal(secondProduct.Id, updatedCart.Items[0].ProductId);
        Assert.Equal(4, updatedCart.Items[0].Quantity);
    }
}
