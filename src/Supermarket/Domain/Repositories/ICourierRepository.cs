using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface ICourierRepository
{
    Task<Courier?> GetByIdAsync(long courierId, CancellationToken cancellationToken = default);

    Task<Courier?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Courier>> GetCouriersAsync(CancellationToken cancellationToken = default);

    Task<Courier> AddAsync(Courier courier, CancellationToken cancellationToken = default);

    Task UpdateAsync(Courier courier, CancellationToken cancellationToken = default);

    Task DeleteAsync(long courierId, CancellationToken cancellationToken = default);
}
