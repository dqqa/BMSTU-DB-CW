namespace Supermarket.WebUI.Models.Management;

public sealed class StoreOrderViewModel
{
    public long OrderId { get; init; }

    public long UserId { get; init; }

    public long AddressId { get; init; }

    public string DeliveryType { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }

    public DateTime PayBeforeUtc { get; init; }

    public decimal TotalCost { get; init; }

    public IReadOnlyCollection<StoreOrderItemViewModel> Items { get; init; } = Array.Empty<StoreOrderItemViewModel>();
}
