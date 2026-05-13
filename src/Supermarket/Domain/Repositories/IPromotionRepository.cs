using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IPromotionRepository
{
    Task<Promotion?> GetByIdAsync(long promotionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Promotion>> GetByProductIdAsync(long productId, CancellationToken cancellationToken = default);

    Task<Promotion> AddAsync(Promotion promotion, CancellationToken cancellationToken = default);

    Task UpdateAsync(Promotion promotion, CancellationToken cancellationToken = default);

    Task DeleteAsync(long promotionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<long>> GetProductIdsAsync(long promotionId, CancellationToken cancellationToken = default);

    Task ReplaceProductAssignmentsAsync(
        long promotionId,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default);
}
