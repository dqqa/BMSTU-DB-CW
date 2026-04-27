namespace Supermarket.Domain.Models;

public sealed record CreateReviewRequest(
    long ProductId,
    int Rating,
    string Text);

public sealed record ProductReviewDto(
    long ReviewId,
    long UserId,
    string Text,
    int Rating,
    DateTime CreatedAtUtc);

public sealed record ProductDetailsDto(
    long ProductId,
    string Name,
    decimal Price,
    decimal Discount,
    decimal FinalPrice,
    double AverageRating,
    IReadOnlyCollection<ProductReviewDto> Reviews);
