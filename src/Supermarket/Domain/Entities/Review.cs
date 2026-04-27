namespace Supermarket.Domain.Entities;

public sealed class Review
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long ProductId { get; set; }

    public string Text { get; set; } = string.Empty;

    public int Rating { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
