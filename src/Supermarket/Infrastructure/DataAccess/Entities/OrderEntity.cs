using Supermarket.Domain.Enums;

namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class OrderEntity
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long StoreId { get; set; }

    public long AddressId { get; set; }

    public long? CourierId { get; set; }

    public OrderStatus Status { get; set; }

    public DeliveryType DeliveryType { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime PayBeforeUtc { get; set; }

    public DateTime? DeliverAtUtc { get; set; }

    public UserEntity? User { get; set; }

    public StoreEntity? Store { get; set; }

    public AddressEntity? Address { get; set; }

    public CourierEntity? Courier { get; set; }

    public List<OrderItemEntity> Items { get; set; } = [];
}
