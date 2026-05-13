namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class PromotionEntity
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string BadgeText { get; set; } = string.Empty;

    public DateTime StartsAtUtc { get; set; }

    public DateTime EndsAtUtc { get; set; }

    public List<ProductPromotionEntity> Products { get; set; } = [];
}
