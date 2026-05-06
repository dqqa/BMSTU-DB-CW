namespace Supermarket.WebUI.Models.Deliveries;

public sealed class DeliveryOrderViewModel
{
    public long OrderId { get; init; }

    public string StoreAddress { get; init; } = string.Empty;

    public string CustomerAddress { get; init; } = string.Empty;

    public long? CourierId { get; init; }

    public string? CourierDisplayName { get; init; }

    public string Status { get; init; } = string.Empty;

    public string DeliveryType { get; init; } = string.Empty;

    public decimal TotalCost { get; init; }

    public DateTime CreatedAtUtc { get; init; }
}
