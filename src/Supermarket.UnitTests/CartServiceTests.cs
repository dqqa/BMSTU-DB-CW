using Supermarket.Domain.Entities;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class CartServiceTests
{
    [Fact]
    public async Task GetCartByUserIdAsync_CreatesCartWhenMissing()
    {
        var service = CreateService([], []);

        var result = await service.GetCartByUserIdAsync(7);

        Assert.Equal(7, result.UserId);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task AddToCartAsync_AddsNewItem()
    {
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m }],
            []);

        var result = await service.AddToCartAsync(7, 1, 2);

        Assert.Single(result.Items);
        Assert.Equal(2, result.Items.Single().Quantity);
    }

    [Fact]
    public async Task RemoveFromCartAsync_RemovesExistingItem()
    {
        var cart = new Cart { Id = 1, UserId = 7, CreatedAtUtc = DateTime.UtcNow };
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m }],
            [cart],
            [new CartItem { Id = 1, CartId = 1, ProductId = 1, Quantity = 2 }]);

        var result = await service.RemoveFromCartAsync(7, 1);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task UpdateCartItemAsync_UpdatesQuantity()
    {
        var cart = new Cart { Id = 1, UserId = 7, CreatedAtUtc = DateTime.UtcNow };
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m }],
            [cart],
            [new CartItem { Id = 1, CartId = 1, ProductId = 1, Quantity = 2 }]);

        var result = await service.UpdateCartItemAsync(7, 1, 5);

        Assert.Equal(5, result.Items.Single().Quantity);
    }

    [Fact]
    public async Task ClearCartAsync_RemovesAllItems()
    {
        var cart = new Cart { Id = 1, UserId = 7, CreatedAtUtc = DateTime.UtcNow };
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m }],
            [cart],
            [new CartItem { Id = 1, CartId = 1, ProductId = 1, Quantity = 2 }]);

        var result = await service.ClearCartAsync(7);

        Assert.Empty(result.Items);
    }

    private static CartService CreateService(
        IEnumerable<Product> products,
        IEnumerable<Cart> carts,
        IEnumerable<CartItem>? items = null) =>
        new(
            new InMemoryCartItemRepository(items),
            new InMemoryCartRepository(carts),
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) },
            new InMemoryProductRepository(products));
}
