namespace Supermarket.Domain.Entities;

public sealed class CartItem
{
    public long Id { get; set; }

    public long CartId { get; set; }

    public long ProductId { get; set; }

    public double Quantity { get; set; }
}
