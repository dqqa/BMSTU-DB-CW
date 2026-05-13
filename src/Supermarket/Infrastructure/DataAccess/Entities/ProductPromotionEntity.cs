namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class ProductPromotionEntity
{
    public long ProductId { get; set; }

    public long PromotionId { get; set; }

    public ProductEntity? Product { get; set; }

    public PromotionEntity? Promotion { get; set; }
}
