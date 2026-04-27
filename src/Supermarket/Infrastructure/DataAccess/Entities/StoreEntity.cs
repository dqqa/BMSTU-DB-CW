namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class StoreEntity
{
    public long Id { get; set; }

    public string Address { get; set; } = string.Empty;

    public decimal Area { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;

    public List<StoreProductEntity> StoreProducts { get; set; } = [];

    public List<OrderEntity> Orders { get; set; } = [];

    public List<ManagerEntity> Managers { get; set; } = [];
}
