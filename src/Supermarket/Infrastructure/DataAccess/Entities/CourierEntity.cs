namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class CourierEntity
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public UserEntity? User { get; set; }

    public List<OrderEntity> Orders { get; set; } = [];
}
