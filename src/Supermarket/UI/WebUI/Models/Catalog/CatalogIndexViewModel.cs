namespace Supermarket.WebUI.Models.Catalog;

public sealed class CatalogIndexViewModel
{
    public string? Query { get; init; }

    public IReadOnlyCollection<ProductListItemViewModel> Products { get; init; } = Array.Empty<ProductListItemViewModel>();
}
