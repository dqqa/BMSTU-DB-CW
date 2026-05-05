using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface IInventoryService
{
    Task<IReadOnlyCollection<StoreProduct>> GetStoreInventoryAsync(long storeId, CancellationToken cancellationToken = default);

    Task<StoreProduct> UpsertInventoryItemAsync(
        long storeId,
        long productId,
        double quantity,
        CancellationToken cancellationToken = default);

    Task DeleteInventoryItemAsync(long storeId, long productId, CancellationToken cancellationToken = default);
}
