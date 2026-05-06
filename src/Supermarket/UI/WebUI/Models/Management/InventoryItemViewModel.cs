namespace Supermarket.WebUI.Models.Management;

public sealed class InventoryItemViewModel
{
    public long ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public string Units { get; init; } = string.Empty;

    public double Quantity { get; init; }
}
