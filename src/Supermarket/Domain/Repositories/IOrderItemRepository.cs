using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IOrderItemRepository
{
    Task<OrderItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OrderItem>> GetByOrderIdAsync(long orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OrderItem>> GetByOrderIdsAsync(
        IReadOnlyCollection<long> orderIds,
        CancellationToken cancellationToken = default);

    Task<OrderItem> AddAsync(OrderItem item, CancellationToken cancellationToken = default);

    Task UpdateAsync(OrderItem item, CancellationToken cancellationToken = default);
}
