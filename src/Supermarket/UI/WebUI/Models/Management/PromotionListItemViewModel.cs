namespace Supermarket.WebUI.Models.Management;

public sealed class PromotionListItemViewModel
{
    public long Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string BadgeText { get; init; } = string.Empty;

    public DateTime StartsAtUtc { get; init; }

    public DateTime EndsAtUtc { get; init; }

    public int ProductCount { get; init; }

    public bool IsActiveNow { get; init; }
}
