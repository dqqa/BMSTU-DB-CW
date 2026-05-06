namespace Supermarket.WebUI.Models.Management;

public sealed class StoreOrderViewModel
{
    public long OrderId { get; init; }

    public string UserDisplayName { get; init; } = string.Empty;

    public string AddressText { get; init; } = string.Empty;

    public string DeliveryType { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }

    public DateTime PayBeforeUtc { get; init; }

    public decimal TotalCost { get; init; }

    public IReadOnlyCollection<StoreOrderItemViewModel> Items { get; init; } = Array.Empty<StoreOrderItemViewModel>();
}
