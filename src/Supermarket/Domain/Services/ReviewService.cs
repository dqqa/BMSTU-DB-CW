using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class ReviewService : IReviewService
{
    private readonly IClock _clock;
    private readonly IProductRepository _productRepository;
    private readonly IReviewRepository _reviewRepository;

    public ReviewService(IClock clock, IProductRepository productRepository, IReviewRepository reviewRepository)
    {
        _clock = clock;
        _productRepository = productRepository;
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<Review>> GetReviewsByProductAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        _ = await _productRepository.GetByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        return await _reviewRepository.GetByProductIdAsync(productId, cancellationToken);
    }

    public async Task<double> GetAverageRatingAsync(long productId, CancellationToken cancellationToken = default)
    {
        var reviews = await GetReviewsByProductAsync(productId, cancellationToken);
        return reviews.Count == 0
            ? 0d
            : Math.Round(reviews.Average(x => x.Rating), 2);
    }

    public async Task<ProductDetailsDto> GetProductDetailsAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        var reviews = await _reviewRepository.GetByProductIdAsync(productId, cancellationToken);
        return Map(product, reviews);
    }

    public async Task<ProductDetailsDto> CreateReviewAsync(
        long userId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateReview(request);

        var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        var existingReview = await _reviewRepository.GetByUserAndProductAsync(
            userId,
            request.ProductId,
            cancellationToken);

        if (existingReview is not null)
        {
            throw new ConflictException("Пользователь уже оставлял отзыв на этот товар.");
        }

        await _reviewRepository.AddAsync(
            new Review
            {
                UserId = userId,
                ProductId = request.ProductId,
                Text = request.Text.Trim(),
                Rating = request.Rating,
                CreatedAtUtc = _clock.UtcNow
            },
            cancellationToken);

        var updatedReviews = await _reviewRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        return Map(product, updatedReviews);
    }

    public async Task<Review> UpdateOwnReviewAsync(
        long userId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var review = await _reviewRepository.GetByUserAndProductAsync(userId, request.ProductId, cancellationToken)
            ?? throw new NotFoundException("У пользователя нет отзыва на этот товар.");

        review.Rating = request.Rating;
        review.Text = request.Text;
        return await UpdateReviewAsync(review, cancellationToken);
    }

    public async Task<Review> UpdateReviewAsync(Review review, CancellationToken cancellationToken = default)
    {
        ValidateReview(new CreateReviewRequest(review.ProductId, review.Rating, review.Text));
        _ = await _productRepository.GetByIdAsync(review.ProductId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        var existingReview = await _reviewRepository.GetByIdAsync(review.Id, cancellationToken)
            ?? throw new NotFoundException("Отзыв не найден.");

        if (existingReview.UserId != review.UserId)
        {
            throw new ValidationException("Пользователь не может изменить чужой отзыв.");
        }

        review.CreatedAtUtc = existingReview.CreatedAtUtc;
        await _reviewRepository.UpdateAsync(review, cancellationToken);
        return review;
    }

    public async Task DeleteReviewAsync(long reviewId, long userId, CancellationToken cancellationToken = default)
    {
        var review = await _reviewRepository.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Отзыв не найден.");

        if (review.UserId != userId)
        {
            throw new ValidationException("Пользователь не может удалить чужой отзыв.");
        }

        await _reviewRepository.DeleteAsync(reviewId, cancellationToken);
    }

    public async Task DeleteOwnReviewAsync(long userId, long productId, CancellationToken cancellationToken = default)
    {
        var review = await _reviewRepository.GetByUserAndProductAsync(userId, productId, cancellationToken)
            ?? throw new NotFoundException("У пользователя нет отзыва на этот товар.");

        await DeleteReviewAsync(review.Id, userId, cancellationToken);
    }

    public async Task DeleteReviewAsModeratorAsync(long reviewId, CancellationToken cancellationToken = default)
    {
        _ = await _reviewRepository.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Отзыв не найден.");

        await _reviewRepository.DeleteAsync(reviewId, cancellationToken);
    }

    private static void ValidateReview(CreateReviewRequest request)
    {
        if (request.Rating is < 1 or > 5)
        {
            throw new ValidationException("Оценка должна быть в диапазоне от 1 до 5.");
        }

        var text = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ValidationException("Текст отзыва обязателен.");
        }

        if (text.Length > 1_000)
        {
            throw new ValidationException("Текст отзыва не должен превышать 1000 символов.");
        }
    }

    private static ProductDetailsDto Map(Product product, IReadOnlyCollection<Review> reviews)
    {
        var averageRating = reviews.Count == 0
            ? 0d
            : Math.Round(reviews.Average(x => x.Rating), 2);

        return new ProductDetailsDto(
            product.Id,
            product.Name,
            product.Price,
            product.Discount,
            product.EffectivePrice,
            averageRating,
            product.Promotions
                .OrderBy(x => x.StartsAtUtc)
                .Select(x => new ProductPromotionDto(
                    x.Id,
                    x.Name,
                    x.BadgeText,
                    x.StartsAtUtc,
                    x.EndsAtUtc))
                .ToArray(),
            reviews
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new ProductReviewDto(
                    x.Id,
                    x.UserId,
                    x.Text,
                    x.Rating,
                    x.CreatedAtUtc))
                .ToArray());
    }
}
