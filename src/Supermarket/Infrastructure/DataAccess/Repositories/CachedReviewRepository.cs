using Supermarket.Domain.Entities;
using Supermarket.Domain.Repositories;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class CachedReviewRepository : IReviewRepository
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);
    private readonly IReviewRepository _inner;
    private readonly ICacheRepository _cache;

    public CachedReviewRepository(IReviewRepository inner, ICacheRepository cache)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<Review?> GetByIdAsync(long reviewId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.Review(reviewId);
        var cached = await _cache.GetAsync<Review>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var review = await _inner.GetByIdAsync(reviewId, cancellationToken);
        if (review is not null)
        {
            await _cache.SetAsync(cacheKey, review, CacheLifetime, cancellationToken);
        }

        return review;
    }

    public async Task<IReadOnlyCollection<Review>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.ReviewsByProduct(productId);
        var cached = await _cache.GetAsync<Review[]>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var reviews = await _inner.GetByProductIdAsync(productId, cancellationToken);
        await _cache.SetAsync(cacheKey, reviews.ToArray(), CacheLifetime, cancellationToken);
        return reviews;
    }

    public async Task<Review?> GetByUserAndProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.ReviewByUserAndProduct(userId, productId);
        var cached = await _cache.GetAsync<Review>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var review = await _inner.GetByUserAndProductAsync(userId, productId, cancellationToken);
        if (review is not null)
        {
            await _cache.SetAsync(cacheKey, review, CacheLifetime, cancellationToken);
        }

        return review;
    }

    public async Task<Review> AddAsync(Review review, CancellationToken cancellationToken = default)
    {
        var created = await _inner.AddAsync(review, cancellationToken);
        await InvalidateReviewAsync(created, cancellationToken);
        return created;
    }

    public async Task UpdateAsync(Review review, CancellationToken cancellationToken = default)
    {
        var existing = await _inner.GetByIdAsync(review.Id, cancellationToken);
        await _inner.UpdateAsync(review, cancellationToken);

        if (existing is not null)
        {
            await InvalidateReviewAsync(existing, cancellationToken);
        }

        await InvalidateReviewAsync(review, cancellationToken);
    }

    public async Task DeleteAsync(long reviewId, CancellationToken cancellationToken = default)
    {
        var existing = await _inner.GetByIdAsync(reviewId, cancellationToken);
        await _inner.DeleteAsync(reviewId, cancellationToken);

        if (existing is not null)
        {
            await InvalidateReviewAsync(existing, cancellationToken);
        }

        await _cache.RemoveAsync(CacheKeys.Review(reviewId), cancellationToken);
    }

    private async Task InvalidateReviewAsync(Review review, CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(CacheKeys.Review(review.Id), cancellationToken);
        await _cache.RemoveAsync(CacheKeys.ReviewsByProduct(review.ProductId), cancellationToken);
        await _cache.RemoveAsync(CacheKeys.ReviewByUserAndProduct(review.UserId, review.ProductId), cancellationToken);
    }
}
