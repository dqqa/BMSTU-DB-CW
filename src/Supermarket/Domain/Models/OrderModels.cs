using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Models;

public sealed record ProductQuantityRequest(
    long ProductId,
    double Quantity);

public sealed record AvailableStoreDto(
    long StoreId,
    string Address,
    decimal EstimatedTotalCost);

public sealed record CreateOrderRequest(
    long UserId,
    long StoreId,
    long AddressId,
    DeliveryType DeliveryType,
    DateTime? DeliverAtUtc = null);

public sealed record OrderItemDto(
    long ProductId,
    string ProductName,
    double Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal TotalPrice);

public sealed record OrderDto(
    long OrderId,
    long UserId,
    long StoreId,
    long AddressId,
    DeliveryType DeliveryType,
    OrderStatus Status,
    DateTime CreatedAtUtc,
    DateTime PayBeforeUtc,
    decimal TotalCost,
    IReadOnlyCollection<OrderItemDto> Items);
