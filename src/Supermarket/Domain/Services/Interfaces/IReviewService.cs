using Supermarket.Domain.Entities;
using Supermarket.Domain.Models;

namespace Supermarket.Domain.Services;

public interface IReviewService
{
    Task<IReadOnlyCollection<Review>> GetReviewsByProductAsync(
        long productId,
        CancellationToken cancellationToken = default);

    Task<double> GetAverageRatingAsync(long productId, CancellationToken cancellationToken = default);

    Task<ProductDetailsDto> GetProductDetailsAsync(long productId, CancellationToken cancellationToken = default);

    Task<ProductDetailsDto> CreateReviewAsync(
        long userId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<Review> UpdateReviewAsync(Review review, CancellationToken cancellationToken = default);

    Task DeleteReviewAsync(long reviewId, long userId, CancellationToken cancellationToken = default);
}
