namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class StoreProductEntity
{
    public long StoreId { get; set; }

    public long ProductId { get; set; }

    public double Quantity { get; set; }

    public StoreEntity? Store { get; set; }

    public ProductEntity? Product { get; set; }
}
