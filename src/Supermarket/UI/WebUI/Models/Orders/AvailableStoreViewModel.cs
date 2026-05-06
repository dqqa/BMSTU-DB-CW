namespace Supermarket.WebUI.Models.Orders;

public sealed class AvailableStoreViewModel
{
    public long StoreId { get; init; }

    public string Address { get; init; } = string.Empty;

    public decimal EstimatedTotalCost { get; init; }
}
