namespace Supermarket.Domain.Entities;

public sealed class StoreProduct
{
    public long StoreId { get; set; }

    public long ProductId { get; set; }

    public double Quantity { get; set; }
}
