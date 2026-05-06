namespace Supermarket.WebUI.Models.Catalog;

public sealed class ProductReviewViewModel
{
    public long ReviewId { get; init; }

    public long UserId { get; init; }

    public string AuthorDisplayName { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public int Rating { get; init; }

    public DateTime CreatedAtUtc { get; init; }
}
