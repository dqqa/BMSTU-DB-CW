using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Entities;

public sealed class Order
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long StoreId { get; set; }

    public long AddressId { get; set; }

    public long? CourierId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DeliveryType DeliveryType { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime PayBeforeUtc { get; set; }

    public DateTime? DeliverAtUtc { get; set; }

    public List<OrderItem> Items { get; set; } = [];

    public decimal TotalCost => Items.Sum(x => x.TotalPrice);
}
