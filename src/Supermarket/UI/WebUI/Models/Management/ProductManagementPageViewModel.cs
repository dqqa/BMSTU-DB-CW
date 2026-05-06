namespace Supermarket.WebUI.Models.Management;

public sealed class ProductManagementPageViewModel
{
    public IReadOnlyCollection<ProductCatalogItemViewModel> Products { get; init; } = Array.Empty<ProductCatalogItemViewModel>();

    public IReadOnlyCollection<ProductCategoryOptionViewModel> Categories { get; init; } = Array.Empty<ProductCategoryOptionViewModel>();

    public ProductEditViewModel EditForm { get; init; } = new();
}
