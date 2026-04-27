using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IOrderRepository
{
    Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Order>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Order>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default);

    Task UpdateAsync(Order order, CancellationToken cancellationToken = default);
}
