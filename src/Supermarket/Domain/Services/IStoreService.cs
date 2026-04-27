using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface IStoreService
{
    Task<Store> GetStoreByIdAsync(long storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Store>> GetStoresAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    Task<Store> CreateStoreAsync(Store store, CancellationToken cancellationToken = default);

    Task<Store> UpdateStoreAsync(Store store, CancellationToken cancellationToken = default);

    Task DeleteStoreAsync(long storeId, CancellationToken cancellationToken = default);
}
