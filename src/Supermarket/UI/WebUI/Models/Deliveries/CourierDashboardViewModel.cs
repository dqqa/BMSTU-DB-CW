namespace Supermarket.WebUI.Models.Deliveries;

public sealed class CourierDashboardViewModel
{
    public long CourierId { get; init; }

    public IReadOnlyCollection<DeliveryOrderViewModel> AvailableOrders { get; init; } = Array.Empty<DeliveryOrderViewModel>();

    public IReadOnlyCollection<DeliveryOrderViewModel> ActiveOrders { get; init; } = Array.Empty<DeliveryOrderViewModel>();
}
