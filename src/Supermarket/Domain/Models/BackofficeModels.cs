using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Models;

public sealed record UserActorState(
    User User,
    Manager? ManagerProfile,
    Courier? CourierProfile);

public sealed record UserProfileDto(
    long UserId,
    string FullName,
    string Email,
    string Login,
    ActorRole ActorRole,
    UserRole Role,
    string? Phone,
    long? ManagerId,
    long? ManagerStoreId,
    DateTime? ManagerHiredAtUtc,
    long? CourierId);

public sealed record DeliveryOrderDto(
    long OrderId,
    long UserId,
    long StoreId,
    string StoreAddress,
    long AddressId,
    string CustomerAddress,
    long? CourierId,
    DeliveryType DeliveryType,
    OrderStatus Status,
    DateTime CreatedAtUtc,
    decimal TotalCost);
