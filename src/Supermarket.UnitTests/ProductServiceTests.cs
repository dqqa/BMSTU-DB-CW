using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class ProductServiceTests
{
    [Fact]
    public async Task GetProductByIdAsync_ReturnsProduct()
    {
        var service = CreateService(
            [new Category { Id = 1, Name = "Milk" }],
            [new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m }]);

        var result = await service.GetProductByIdAsync(1);

        Assert.Equal("Молоко", result.Name);
    }

    [Fact]
    public async Task GetProductsAsync_ReturnsRequestedPage()
    {
        var service = CreateService(
            [new Category { Id = 1, Name = "Milk" }],
            [
                new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m },
                new Product { Id = 2, CategoryId = 1, Name = "Кефир", Price = 80m }
            ]);

        var result = await service.GetProductsAsync(2, 1);

        var product = Assert.Single(result);
        Assert.Equal(2, product.Id);
    }

    [Fact]
    public async Task GetProductsByCategoryAsync_ReturnsCategoryProducts()
    {
        var service = CreateService(
            [new Category { Id = 1, Name = "Milk" }, new Category { Id = 2, Name = "Bread" }],
            [
                new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m },
                new Product { Id = 2, CategoryId = 2, Name = "Хлеб", Price = 80m }
            ]);

        var result = await service.GetProductsByCategoryAsync(1);

        var product = Assert.Single(result);
        Assert.Equal("Молоко", product.Name);
    }

    [Fact]
    public async Task SearchProductsAsync_ReturnsMatchedProducts()
    {
        var service = CreateService(
            [new Category { Id = 1, Name = "Milk" }],
            [
                new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m },
                new Product { Id = 2, CategoryId = 1, Name = "Кефир", Price = 80m }
            ]);

        var result = await service.SearchProductsAsync("мол", 10);

        var product = Assert.Single(result);
        Assert.Equal(1, product.Id);
    }

    [Fact]
    public async Task CreateProductAsync_AddsProduct()
    {
        var service = CreateService([new Category { Id = 1, Name = "Milk" }], []);

        var result = await service.CreateProductAsync(new Product { CategoryId = 1, Name = "Молоко", Price = 100m });

        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task UpdateProductAsync_UpdatesProduct()
    {
        var service = CreateService(
            [new Category { Id = 1, Name = "Milk" }],
            [new Product { Id = 1, CategoryId = 1, Name = "Старое", Price = 50m }]);

        var result = await service.UpdateProductAsync(new Product { Id = 1, CategoryId = 1, Name = "Новое", Price = 75m });

        Assert.Equal("Новое", result.Name);
    }

    [Fact]
    public async Task DeleteProductAsync_RemovesProduct()
    {
        var service = CreateService(
            [new Category { Id = 1, Name = "Milk" }],
            [new Product { Id = 1, CategoryId = 1, Name = "Старое", Price = 50m }]);

        await service.DeleteProductAsync(1);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetProductByIdAsync(1));
    }

    private static ProductService CreateService(IEnumerable<Category> categories, IEnumerable<Product> products) =>
        new(new InMemoryCategoryRepository(categories), new InMemoryProductRepository(products));
}
