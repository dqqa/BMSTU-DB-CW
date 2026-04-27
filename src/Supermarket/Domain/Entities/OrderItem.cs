namespace Supermarket.Domain.Entities;

public sealed class OrderItem
{
    public long Id { get; set; }

    public long OrderId { get; set; }

    public long ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public double Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Discount { get; set; }

    public decimal EffectiveUnitPrice => UnitPrice * (1m - (Discount / 100m));

    public decimal TotalPrice => EffectiveUnitPrice * (decimal)Quantity;
}
