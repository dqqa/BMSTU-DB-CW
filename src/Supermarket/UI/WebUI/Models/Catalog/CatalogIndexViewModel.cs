namespace Supermarket.WebUI.Models.Catalog;

public sealed class CatalogIndexViewModel
{
    public string? Query { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage { get; init; }

    public IReadOnlyCollection<ProductListItemViewModel> Products { get; init; } = Array.Empty<ProductListItemViewModel>();
}
