using Supermarket.Domain.Enums;
using Supermarket.Domain.Models;

namespace Supermarket.Domain.Services;

public interface IOrderService
{
    Task<OrderDto> GetOrderByIdAsync(long orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OrderDto>> GetOrdersByUserAsync(long userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OrderDto>> GetOrdersByStoreAsync(long storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AvailableStoreDto>> GetAvailableStoresAsync(
        long userId,
        CancellationToken cancellationToken = default);

    Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);

    Task<OrderDto> ConfirmOrderAsync(long userId, long orderId, CancellationToken cancellationToken = default);

    Task UpdateOrderStatusAsync(long orderId, OrderStatus status, CancellationToken cancellationToken = default);
}
