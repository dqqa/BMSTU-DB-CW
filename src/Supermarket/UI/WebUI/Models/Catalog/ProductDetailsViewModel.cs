namespace Supermarket.WebUI.Models.Catalog;

public sealed class ProductDetailsViewModel
{
    public long ProductId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Units { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public decimal Discount { get; init; }

    public decimal FinalPrice { get; init; }

    public double AverageRating { get; init; }

    public IReadOnlyCollection<PromotionBadgeViewModel> ActivePromotions { get; init; } = Array.Empty<PromotionBadgeViewModel>();

    public IReadOnlyCollection<ProductReviewViewModel> Reviews { get; init; } = Array.Empty<ProductReviewViewModel>();

    public bool CanManageOwnReview { get; init; }

    public bool HasOwnReview { get; init; }

    public EditReviewViewModel ReviewForm { get; init; } = new();
}
