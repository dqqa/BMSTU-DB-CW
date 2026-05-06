using Supermarket.WebUI.Models.Catalog;

namespace Supermarket.WebUI.Models.Management;

public sealed class ModerationReviewsPageViewModel
{
    public long? ProductId { get; init; }

    public string? ProductName { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyCollection<ProductReviewViewModel> Reviews { get; init; } = Array.Empty<ProductReviewViewModel>();
}
