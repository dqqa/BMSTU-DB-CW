using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Repositories;

public interface IOrderRepository
{
    Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Order>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Order>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Order>> GetByDeliveryTypeAndStatusesAsync(
        DeliveryType deliveryType,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Order>> GetByCourierIdAndStatusesAsync(
        long courierId,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(Order order, CancellationToken cancellationToken = default);
}
