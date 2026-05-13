namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class ProductEntity
{
    public long Id { get; set; }

    public long CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Units { get; set; } = string.Empty;

    public decimal Discount { get; set; }

    public CategoryEntity? Category { get; set; }

    public List<StoreProductEntity> StoreProducts { get; set; } = [];

    public List<ReviewEntity> Reviews { get; set; } = [];

    public List<ProductPromotionEntity> Promotions { get; set; } = [];
}
