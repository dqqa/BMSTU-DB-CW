using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IReviewRepository
{
    Task<Review?> GetByIdAsync(long reviewId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Review>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default);

    Task<Review?> GetByUserAndProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken = default);

    Task<Review> AddAsync(Review review, CancellationToken cancellationToken = default);

    Task UpdateAsync(Review review, CancellationToken cancellationToken = default);

    Task DeleteAsync(long reviewId, CancellationToken cancellationToken = default);
}
