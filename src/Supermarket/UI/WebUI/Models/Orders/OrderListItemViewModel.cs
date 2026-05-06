namespace Supermarket.WebUI.Models.Orders;

public sealed class OrderListItemViewModel
{
    public long OrderId { get; init; }

    public long StoreId { get; init; }

    public long AddressId { get; init; }

    public string DeliveryType { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }

    public DateTime PayBeforeUtc { get; init; }

    public decimal TotalCost { get; init; }

    public IReadOnlyCollection<OrderItemViewModel> Items { get; init; } = Array.Empty<OrderItemViewModel>();
}
