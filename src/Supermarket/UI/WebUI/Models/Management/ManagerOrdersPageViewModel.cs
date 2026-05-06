namespace Supermarket.WebUI.Models.Management;

public sealed class ManagerOrdersPageViewModel
{
    public string StoreAddress { get; init; } = string.Empty;

    public IReadOnlyCollection<StoreOrderViewModel> Orders { get; init; } = Array.Empty<StoreOrderViewModel>();
}
