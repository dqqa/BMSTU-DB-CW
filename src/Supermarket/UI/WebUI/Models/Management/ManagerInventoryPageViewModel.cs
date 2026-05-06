namespace Supermarket.WebUI.Models.Management;

public sealed class ManagerInventoryPageViewModel
{
    public long StoreId { get; init; }

    public IReadOnlyCollection<ProductCatalogItemViewModel> CatalogProducts { get; init; } = Array.Empty<ProductCatalogItemViewModel>();

    public IReadOnlyCollection<InventoryItemViewModel> InventoryItems { get; init; } = Array.Empty<InventoryItemViewModel>();

    public InventoryEditViewModel EditForm { get; init; } = new();
}
