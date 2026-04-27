namespace Supermarket.Domain.Entities;

public sealed class Manager
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long StoreId { get; set; }

    public DateTime HiredAtUtc { get; set; }
}
