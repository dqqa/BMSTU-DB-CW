namespace Supermarket.Domain.Entities;

public sealed class Product
{
    public long Id { get; set; }

    public long CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Units { get; set; } = string.Empty;

    public decimal Discount { get; set; }

    public List<Promotion> Promotions { get; set; } = [];

    public bool HasActivePromotion(DateTime utcNow) => Promotions.Any(x => x.IsActiveAt(utcNow));

    public decimal EffectivePrice => Price * (1m - (Discount / 100m));
}
