namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class CartEntity
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public UserEntity? User { get; set; }

    public List<CartItemEntity> Items { get; set; } = [];
}
