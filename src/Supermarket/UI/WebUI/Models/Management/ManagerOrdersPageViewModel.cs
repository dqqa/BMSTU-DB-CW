namespace Supermarket.WebUI.Models.Management;

public sealed class ManagerOrdersPageViewModel
{
    public long StoreId { get; init; }

    public IReadOnlyCollection<StoreOrderViewModel> Orders { get; init; } = Array.Empty<StoreOrderViewModel>();
}
