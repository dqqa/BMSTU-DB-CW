namespace Supermarket.WebUI.Models.Management;

public sealed class ProductManagementPageViewModel
{
    public string? SearchQuery { get; init; }

    public bool IsEditing { get; init; }

    public string? EditingProductName { get; init; }

    public IReadOnlyCollection<ProductCatalogItemViewModel> SearchResults { get; init; } = Array.Empty<ProductCatalogItemViewModel>();

    public IReadOnlyCollection<ProductCategoryOptionViewModel> Categories { get; init; } = Array.Empty<ProductCategoryOptionViewModel>();

    public ProductEditViewModel EditForm { get; init; } = new();
}
