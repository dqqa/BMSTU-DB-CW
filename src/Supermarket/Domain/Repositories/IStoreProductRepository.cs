using Supermarket.Domain.Entities;
using Supermarket.Domain.Models;

namespace Supermarket.Domain.Repositories;

public interface IStoreProductRepository
{
    Task<StoreProduct?> GetStoreProductAsync(
        long storeId,
        long productId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<StoreProduct>> GetProductsByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<StoreProduct>> GetStoresByProductAsync(
        long productId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<StoreProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default);

    Task<StoreProduct> AddAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default);

    Task UpdateAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default);

    Task DeleteAsync(long storeId, long productId, CancellationToken cancellationToken = default);

    Task DecreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default);

    Task IncreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default);
}
