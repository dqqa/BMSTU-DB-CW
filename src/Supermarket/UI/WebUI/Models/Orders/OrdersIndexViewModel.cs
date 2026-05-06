namespace Supermarket.WebUI.Models.Orders;

public sealed class OrdersIndexViewModel
{
    public IReadOnlyCollection<OrderListItemViewModel> Orders { get; init; } = Array.Empty<OrderListItemViewModel>();
}
