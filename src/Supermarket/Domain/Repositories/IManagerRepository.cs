using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IManagerRepository
{
    Task<Manager?> GetByIdAsync(long managerId, CancellationToken cancellationToken = default);

    Task<Manager?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Manager>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default);

    Task<Manager> AddAsync(Manager manager, CancellationToken cancellationToken = default);

    Task UpdateAsync(Manager manager, CancellationToken cancellationToken = default);

    Task DeleteAsync(long managerId, CancellationToken cancellationToken = default);
}
