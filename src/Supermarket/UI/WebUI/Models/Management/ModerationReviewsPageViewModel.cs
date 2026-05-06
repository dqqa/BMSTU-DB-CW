using Supermarket.WebUI.Models.Catalog;

namespace Supermarket.WebUI.Models.Management;

public sealed class ModerationReviewsPageViewModel
{
    public string? SearchQuery { get; init; }

    public long? ProductId { get; init; }

    public string? ProductName { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyCollection<ProductCatalogItemViewModel> FoundProducts { get; init; } = Array.Empty<ProductCatalogItemViewModel>();

    public IReadOnlyCollection<ProductReviewViewModel> Reviews { get; init; } = Array.Empty<ProductReviewViewModel>();
}
