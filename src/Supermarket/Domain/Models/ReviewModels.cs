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

public sealed record ProductPromotionDto(
    long PromotionId,
    string Name,
    string BadgeText,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc);

public sealed record ProductDetailsDto(
    long ProductId,
    string Name,
    decimal Price,
    decimal Discount,
    decimal FinalPrice,
    double AverageRating,
    IReadOnlyCollection<ProductPromotionDto> Promotions,
    IReadOnlyCollection<ProductReviewDto> Reviews);
