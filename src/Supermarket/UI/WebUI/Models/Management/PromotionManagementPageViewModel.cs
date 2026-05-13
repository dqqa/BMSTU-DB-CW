namespace Supermarket.WebUI.Models.Management;

public sealed class PromotionManagementPageViewModel
{
    public string? ProductQuery { get; init; }

    public bool IsEditing { get; init; }

    public string? EditingPromotionName { get; init; }

    public IReadOnlyCollection<ProductCatalogItemViewModel> ProductOptions { get; init; } = Array.Empty<ProductCatalogItemViewModel>();

    public IReadOnlyCollection<PromotionListItemViewModel> Promotions { get; init; } = Array.Empty<PromotionListItemViewModel>();

    public PromotionEditViewModel EditForm { get; init; } = new();
}
