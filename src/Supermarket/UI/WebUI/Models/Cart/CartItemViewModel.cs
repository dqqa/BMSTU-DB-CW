namespace Supermarket.WebUI.Models.Cart;

public sealed class CartItemViewModel
{
    public long ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string Units { get; init; } = string.Empty;

    public double Quantity { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal Discount { get; init; }

    public decimal FinalUnitPrice { get; init; }

    public decimal TotalPrice { get; init; }
}
