using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface IPromotionService
{
    Task<Promotion> GetPromotionByIdAsync(long promotionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default);

    Task<Promotion> CreatePromotionAsync(Promotion promotion, IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default);

    Task<Promotion> UpdatePromotionAsync(Promotion promotion, IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default);

    Task DeletePromotionAsync(long promotionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetPromotionProductsAsync(long promotionId, CancellationToken cancellationToken = default);
}
