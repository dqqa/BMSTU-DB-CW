using Supermarket.WebUI.Models.Deliveries;

namespace Supermarket.WebUI.Models.Management;

public sealed class ManagerDeliveryPageViewModel
{
    public long StoreId { get; init; }

    public IReadOnlyCollection<DeliveryOrderViewModel> Orders { get; init; } = Array.Empty<DeliveryOrderViewModel>();

    public IReadOnlyCollection<CourierOptionViewModel> Couriers { get; init; } = Array.Empty<CourierOptionViewModel>();
}
