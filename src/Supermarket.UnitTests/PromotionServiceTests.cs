using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class PromotionServiceTests
{
    private static readonly FakeClock Clock = new()
    {
        UtcNow = new DateTime(2026, 5, 13, 12, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public async Task CreatePromotionAsync_CreatesPromotionAndAssignments()
    {
        var productRepository = new InMemoryProductRepository(
            [new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m }]);
        var promotionRepository = new InMemoryPromotionRepository();
        var service = new PromotionService(Clock, productRepository, promotionRepository);

        var created = await service.CreatePromotionAsync(
            new Promotion
            {
                Name = "Весенняя акция",
                Description = "Показывать первым",
                BadgeText = "Акция",
                StartsAtUtc = Clock.UtcNow,
                EndsAtUtc = Clock.UtcNow.AddDays(5)
            },
            [1]);

        Assert.True(created.Id > 0);

        var promotionProducts = await service.GetPromotionProductsAsync(created.Id);
        var promotionProduct = Assert.Single(promotionProducts);
        Assert.Equal(1, promotionProduct.Id);
    }

    [Fact]
    public async Task CreatePromotionAsync_Throws_WhenNoProductsSelected()
    {
        var productRepository = new InMemoryProductRepository(
            [new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m }]);
        var service = new PromotionService(Clock, productRepository, new InMemoryPromotionRepository());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreatePromotionAsync(
                new Promotion
                {
                    Name = "Весенняя акция",
                    Description = "Показывать первым",
                    BadgeText = "Акция",
                    StartsAtUtc = Clock.UtcNow,
                    EndsAtUtc = Clock.UtcNow.AddDays(5)
                },
                []));
    }

    [Fact]
    public async Task UpdatePromotionAsync_ReplacesAssignedProducts()
    {
        var products = new[]
        {
            new Product { Id = 1, CategoryId = 1, Name = "Молоко", Price = 100m },
            new Product { Id = 2, CategoryId = 1, Name = "Кефир", Price = 80m }
        };
        var promotion = new Promotion
        {
            Id = 1,
            Name = "Весенняя акция",
            Description = "Показывать первым",
            BadgeText = "Акция",
            StartsAtUtc = Clock.UtcNow,
            EndsAtUtc = Clock.UtcNow.AddDays(5)
        };

        var promotionRepository = new InMemoryPromotionRepository(
            [promotion],
            new Dictionary<long, IReadOnlyCollection<long>> { [1] = [1] });
        var service = new PromotionService(Clock, new InMemoryProductRepository(products), promotionRepository);

        promotion.BadgeText = "Топ";
        await service.UpdatePromotionAsync(promotion, [2]);

        var promotionProducts = await service.GetPromotionProductsAsync(1);
        var promotionProduct = Assert.Single(promotionProducts);
        Assert.Equal(2, promotionProduct.Id);
    }
}
