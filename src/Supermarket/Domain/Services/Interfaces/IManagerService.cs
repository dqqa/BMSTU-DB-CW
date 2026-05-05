using Supermarket.Domain.Entities;
using Supermarket.Domain.Models;

namespace Supermarket.Domain.Services;

public interface IManagerService
{
    Task<Manager> GetManagerByIdAsync(long managerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Manager>> GetManagersByStoreAsync(long storeId, CancellationToken cancellationToken = default);

    Task<Manager> CreateManagerAsync(Manager manager, CancellationToken cancellationToken = default);

    Task<Manager> UpdateManagerAsync(Manager manager, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DeliveryOrderDto>> GetStoreDeliveryOrdersAsync(
        long storeId,
        CancellationToken cancellationToken = default);

    Task<Order> AssignCourierToStoreOrderAsync(
        long storeId,
        long courierId,
        long orderId,
        CancellationToken cancellationToken = default);

    Task<Order> CompleteStoreDeliveryAsync(
        long storeId,
        long orderId,
        CancellationToken cancellationToken = default);
}
