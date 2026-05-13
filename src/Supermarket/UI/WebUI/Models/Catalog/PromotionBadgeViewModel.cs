namespace Supermarket.WebUI.Models.Catalog;

public sealed class PromotionBadgeViewModel
{
    public long Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string BadgeText { get; init; } = string.Empty;

    public DateTime StartsAtUtc { get; init; }

    public DateTime EndsAtUtc { get; init; }
}
