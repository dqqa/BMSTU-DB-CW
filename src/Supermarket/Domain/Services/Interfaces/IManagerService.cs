using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface IManagerService
{
    Task<Manager> GetManagerByIdAsync(long managerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Manager>> GetManagersByStoreAsync(long storeId, CancellationToken cancellationToken = default);

    Task<Manager> CreateManagerAsync(Manager manager, CancellationToken cancellationToken = default);

    Task<Manager> UpdateManagerAsync(Manager manager, CancellationToken cancellationToken = default);
}
