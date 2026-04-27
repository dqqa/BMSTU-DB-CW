using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IStoreRepository
{
    Task<Store?> GetByIdAsync(long storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Store>> GetStoresAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Store>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Store> AddAsync(Store store, CancellationToken cancellationToken = default);

    Task UpdateAsync(Store store, CancellationToken cancellationToken = default);

    Task DeleteAsync(long storeId, CancellationToken cancellationToken = default);
}
