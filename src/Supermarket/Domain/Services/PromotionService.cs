using Supermarket.Domain.Entities;
using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class PromotionService : IPromotionService
{
    private readonly IClock _clock;
    private readonly IProductRepository _productRepository;
    private readonly IPromotionRepository _promotionRepository;

    public PromotionService(
        IClock clock,
        IProductRepository productRepository,
        IPromotionRepository promotionRepository)
    {
        _clock = clock;
        _productRepository = productRepository;
        _promotionRepository = promotionRepository;
    }

    public async Task<Promotion> GetPromotionByIdAsync(long promotionId, CancellationToken cancellationToken = default) =>
        await _promotionRepository.GetByIdAsync(promotionId, cancellationToken)
            ?? throw new NotFoundException("Акция не найдена.");

    public Task<IReadOnlyCollection<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default) =>
        _promotionRepository.GetPromotionsAsync(cancellationToken);

    public async Task<Promotion> CreatePromotionAsync(
        Promotion promotion,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        ValidatePromotion(promotion);
        await EnsureProductsExistAsync(productIds, cancellationToken);

        var created = await _promotionRepository.AddAsync(promotion, cancellationToken);
        await _promotionRepository.ReplaceProductAssignmentsAsync(created.Id, NormalizeProductIds(productIds), cancellationToken);
        return created;
    }

    public async Task<Promotion> UpdatePromotionAsync(
        Promotion promotion,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        _ = await GetPromotionByIdAsync(promotion.Id, cancellationToken);
        ValidatePromotion(promotion);
        await EnsureProductsExistAsync(productIds, cancellationToken);

        await _promotionRepository.UpdateAsync(promotion, cancellationToken);
        await _promotionRepository.ReplaceProductAssignmentsAsync(promotion.Id, NormalizeProductIds(productIds), cancellationToken);
        return promotion;
    }

    public async Task DeletePromotionAsync(long promotionId, CancellationToken cancellationToken = default)
    {
        _ = await GetPromotionByIdAsync(promotionId, cancellationToken);
        await _promotionRepository.DeleteAsync(promotionId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Product>> GetPromotionProductsAsync(
        long promotionId,
        CancellationToken cancellationToken = default)
    {
        _ = await GetPromotionByIdAsync(promotionId, cancellationToken);

        var productIds = await _promotionRepository.GetProductIdsAsync(promotionId, cancellationToken);
        return await _productRepository.GetByIdsAsync(productIds, cancellationToken);
    }

    private void ValidatePromotion(Promotion promotion)
    {
        if (string.IsNullOrWhiteSpace(promotion.Name))
        {
            throw new ValidationException("Название акции обязательно.");
        }

        if (string.IsNullOrWhiteSpace(promotion.BadgeText))
        {
            throw new ValidationException("Текст бейджа акции обязателен.");
        }

        if (promotion.EndsAtUtc < promotion.StartsAtUtc)
        {
            throw new ValidationException("Дата окончания акции не может быть раньше даты начала.");
        }

        if (promotion.EndsAtUtc < _clock.UtcNow)
        {
            throw new ValidationException("Нельзя создавать или обновлять акцию, уже завершившуюся в прошлом.");
        }
    }

    private async Task EnsureProductsExistAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken)
    {
        var normalizedIds = NormalizeProductIds(productIds);
        if (normalizedIds.Count == 0)
        {
            throw new ValidationException("Нужно выбрать хотя бы один товар для акции.");
        }

        var products = await _productRepository.GetByIdsAsync(normalizedIds, cancellationToken);
        if (products.Count != normalizedIds.Count)
        {
            throw new NotFoundException("Не все выбранные товары существуют.");
        }
    }

    private static IReadOnlyCollection<long> NormalizeProductIds(IReadOnlyCollection<long> productIds)
    {
        var normalizedIds = productIds
            .Where(x => x > 0)
            .Distinct()
            .ToArray();

        return normalizedIds;
    }
}
