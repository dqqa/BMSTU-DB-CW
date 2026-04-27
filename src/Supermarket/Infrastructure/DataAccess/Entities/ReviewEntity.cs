namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class ReviewEntity
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long ProductId { get; set; }

    public string Text { get; set; } = string.Empty;

    public int Rating { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public UserEntity? User { get; set; }

    public ProductEntity? Product { get; set; }
}
