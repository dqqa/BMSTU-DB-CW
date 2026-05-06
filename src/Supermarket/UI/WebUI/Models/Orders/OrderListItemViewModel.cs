namespace Supermarket.WebUI.Models.Orders;

public sealed class OrderListItemViewModel
{
    public long OrderId { get; init; }

    public string StoreAddress { get; init; } = string.Empty;

    public string AddressText { get; init; } = string.Empty;

    public string DeliveryType { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }

    public DateTime PayBeforeUtc { get; init; }

    public decimal TotalCost { get; init; }

    public IReadOnlyCollection<OrderItemViewModel> Items { get; init; } = Array.Empty<OrderItemViewModel>();
}
