using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class ReviewServiceTests
{
    [Fact]
    public async Task GetProductDetailsAsync_ReturnsProductWithAverageRating()
    {
        var service = CreateService(
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 10m }
            ],
            [
                new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 5, Text = "Отлично", CreatedAtUtc = new DateTime(2026, 4, 27, 9, 0, 0, DateTimeKind.Utc) },
                new Review { Id = 2, UserId = 8, ProductId = 1, Rating = 3, Text = "Нормально", CreatedAtUtc = new DateTime(2026, 4, 27, 8, 0, 0, DateTimeKind.Utc) }
            ]);

        var result = await service.GetProductDetailsAsync(1);

        Assert.Equal(4d, result.AverageRating);
        Assert.Equal(90m, result.FinalPrice);
        Assert.Equal(2, result.Reviews.Count);
    }

    [Fact]
    public async Task CreateReviewAsync_SavesReview_AndReturnsUpdatedProductDetails()
    {
        var service = CreateService(
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }
            ],
            [
                new Review { Id = 1, UserId = 8, ProductId = 1, Rating = 4, Text = "Хорошо", CreatedAtUtc = new DateTime(2026, 4, 27, 8, 0, 0, DateTimeKind.Utc) }
            ]);

        var result = await service.CreateReviewAsync(7, new CreateReviewRequest(1, 5, "Очень понравилось"));

        Assert.Equal(4.5d, result.AverageRating);
        Assert.Equal(2, result.Reviews.Count);
        Assert.Equal("Очень понравилось", result.Reviews.First().Text);
    }

    [Fact]
    public async Task CreateReviewAsync_ThrowsConflict_WhenReviewAlreadyExists()
    {
        var service = CreateService(
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }
            ],
            [
                new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 4, Text = "Хорошо", CreatedAtUtc = new DateTime(2026, 4, 27, 8, 0, 0, DateTimeKind.Utc) }
            ]);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateReviewAsync(
            7,
            new CreateReviewRequest(1, 5, "Еще один отзыв")));
    }

    [Fact]
    public async Task CreateReviewAsync_ThrowsValidation_WhenReviewTextIsEmpty()
    {
        var service = CreateService(
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }
            ],
            []);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateReviewAsync(
            7,
            new CreateReviewRequest(1, 5, "   ")));
    }

    [Fact]
    public async Task GetReviewsByProductAsync_ReturnsReviews()
    {
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }],
            [new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 5, Text = "Хорошо", CreatedAtUtc = DateTime.UtcNow }]);

        var result = await service.GetReviewsByProductAsync(1);

        Assert.Single(result);
    }

    [Fact]
    public async Task GetAverageRatingAsync_ReturnsAverage()
    {
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }],
            [
                new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 5, Text = "Хорошо", CreatedAtUtc = DateTime.UtcNow },
                new Review { Id = 2, UserId = 8, ProductId = 1, Rating = 3, Text = "Нормально", CreatedAtUtc = DateTime.UtcNow }
            ]);

        var result = await service.GetAverageRatingAsync(1);

        Assert.Equal(4d, result);
    }

    [Fact]
    public async Task UpdateReviewAsync_UpdatesReview()
    {
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }],
            [new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 4, Text = "Хорошо", CreatedAtUtc = DateTime.UtcNow }]);

        var result = await service.UpdateReviewAsync(new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 5, Text = "Отлично" });

        Assert.Equal(5, result.Rating);
        Assert.Equal("Отлично", result.Text);
    }

    [Fact]
    public async Task DeleteReviewAsync_RemovesReview()
    {
        var service = CreateService(
            [new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }],
            [new Review { Id = 1, UserId = 7, ProductId = 1, Rating = 4, Text = "Хорошо", CreatedAtUtc = DateTime.UtcNow }]);

        await service.DeleteReviewAsync(1, 7);

        var reviews = await service.GetReviewsByProductAsync(1);
        Assert.Empty(reviews);
    }

    private static ReviewService CreateService(IEnumerable<Product> products, IEnumerable<Review> reviews)
    {
        return new ReviewService(
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) },
            new InMemoryProductRepository(products),
            new InMemoryReviewRepository(reviews));
    }
}
