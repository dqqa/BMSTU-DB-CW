using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Models;

namespace Supermarket.Domain.Services;

public interface ICourierService
{
    Task<Courier> GetCourierByIdAsync(long courierId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Courier>> GetAvailableCouriersAsync(long storeId, CancellationToken cancellationToken = default);

    Task<Order> AssignCourierToOrderAsync(long courierId, long orderId, CancellationToken cancellationToken = default);

    Task<Order> UpdateDeliveryStatusAsync(long orderId, OrderStatus status, CancellationToken cancellationToken = default);

    Task<Order> CompleteOwnDeliveryAsync(long courierId, long orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DeliveryOrderDto>> GetAvailableDeliveryOrdersAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DeliveryOrderDto>> GetActiveDeliveryOrdersAsync(
        long courierId,
        CancellationToken cancellationToken = default);
}
