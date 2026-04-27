namespace Supermarket.Domain.Entities;

public sealed class Product
{
    public long Id { get; set; }

    public long CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Units { get; set; } = string.Empty;

    public decimal Discount { get; set; }

    public decimal EffectivePrice => Price * (1m - (Discount / 100m));
}
