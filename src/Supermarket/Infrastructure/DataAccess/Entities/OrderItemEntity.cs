namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class OrderItemEntity
{
    public long Id { get; set; }

    public long OrderId { get; set; }

    public long ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public double Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Discount { get; set; }

    public OrderEntity? Order { get; set; }

    public ProductEntity? Product { get; set; }
}
