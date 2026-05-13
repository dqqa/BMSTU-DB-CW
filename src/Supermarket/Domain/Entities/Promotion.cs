namespace Supermarket.Domain.Entities;

public sealed class Promotion
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string BadgeText { get; set; } = string.Empty;

    public DateTime StartsAtUtc { get; set; }

    public DateTime EndsAtUtc { get; set; }

    public bool IsActiveAt(DateTime utcNow) =>
        StartsAtUtc <= utcNow && utcNow <= EndsAtUtc;
}
