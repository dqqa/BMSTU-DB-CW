namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class ManagerEntity
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long StoreId { get; set; }

    public DateTime HiredAtUtc { get; set; }

    public UserEntity? User { get; set; }

    public StoreEntity? Store { get; set; }
}
