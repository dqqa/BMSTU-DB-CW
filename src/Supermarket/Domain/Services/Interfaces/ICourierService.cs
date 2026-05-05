using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Services;

public interface ICourierService
{
    Task<Courier> GetCourierByIdAsync(long courierId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Courier>> GetAvailableCouriersAsync(long storeId, CancellationToken cancellationToken = default);

    Task<Order> AssignCourierToOrderAsync(long courierId, long orderId, CancellationToken cancellationToken = default);

    Task<Order> UpdateDeliveryStatusAsync(long orderId, OrderStatus status, CancellationToken cancellationToken = default);
}
