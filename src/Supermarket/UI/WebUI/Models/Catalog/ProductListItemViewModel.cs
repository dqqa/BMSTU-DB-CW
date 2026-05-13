namespace Supermarket.WebUI.Models.Catalog;

public sealed class ProductListItemViewModel
{
    public long Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public decimal Discount { get; init; }

    public decimal FinalPrice { get; init; }

    public string Units { get; init; } = string.Empty;

    public IReadOnlyCollection<PromotionBadgeViewModel> ActivePromotions { get; init; } = Array.Empty<PromotionBadgeViewModel>();
}
