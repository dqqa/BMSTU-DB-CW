namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class CartItemEntity
{
    public long Id { get; set; }

    public long CartId { get; set; }

    public long ProductId { get; set; }

    public double Quantity { get; set; }

    public CartEntity? Cart { get; set; }

    public ProductEntity? Product { get; set; }
}
