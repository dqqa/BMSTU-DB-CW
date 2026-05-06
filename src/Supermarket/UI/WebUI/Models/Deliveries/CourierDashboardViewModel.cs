namespace Supermarket.WebUI.Models.Deliveries;

public sealed class CourierDashboardViewModel
{
    public string CourierDisplayName { get; init; } = string.Empty;

    public IReadOnlyCollection<DeliveryOrderViewModel> AvailableOrders { get; init; } = Array.Empty<DeliveryOrderViewModel>();

    public IReadOnlyCollection<DeliveryOrderViewModel> ActiveOrders { get; init; } = Array.Empty<DeliveryOrderViewModel>();
}
