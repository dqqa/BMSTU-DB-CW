namespace Supermarket.WebUI.Models.Cart;

public sealed class CartPageViewModel
{
    public IReadOnlyCollection<CartItemViewModel> Items { get; init; } = Array.Empty<CartItemViewModel>();

    public decimal TotalCost { get; init; }
}
