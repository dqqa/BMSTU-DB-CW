using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Repositories;
using static Supermarket.Infrastructure.DataAccess.FileSystem.FileRepositoryUtilities;
using static Supermarket.Infrastructure.DataAccess.FileSystem.FileSnapshotValidation;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal sealed class FilePromotionRepository : IPromotionRepository
{
    private readonly ICacheRepository _cacheRepository;
    private readonly FileDatabaseStore _store;

    public FilePromotionRepository(FileDatabaseStore store, ICacheRepository cacheRepository)
    {
        _store = store;
        _cacheRepository = cacheRepository;
    }

    public Task<Promotion?> GetByIdAsync(long promotionId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => Clone(snapshot.Promotions.SingleOrDefault(x => x.Id == promotionId)),
            cancellationToken);

    public Task<IReadOnlyCollection<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.Promotions.OrderByDescending(x => x.StartsAtUtc).ThenBy(x => x.Name)),
            cancellationToken);

    public Task<IReadOnlyCollection<Promotion>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(
                snapshot.ProductPromotions
                    .Where(x => x.ProductId == productId)
                    .Join(snapshot.Promotions, x => x.PromotionId, x => x.Id, (_, promotion) => promotion)
                    .OrderByDescending(x => x.StartsAtUtc)
                    .ThenBy(x => x.Name)),
            cancellationToken);

    public Task<Promotion> AddAsync(Promotion promotion, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(promotion, nameof(promotion));
            ValidateRequired(promotion.Name, nameof(promotion.Name));
            ValidateRequired(promotion.BadgeText, nameof(promotion.BadgeText));

            var stored = Clone(promotion);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextPromotionId++;
            }

            snapshot.Promotions.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Promotion promotion, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(promotion, nameof(promotion));
            ValidatePositiveId(promotion.Id, nameof(promotion.Id));

            var index = snapshot.Promotions.FindIndex(x => x.Id == promotion.Id);
            if (index < 0)
            {
                throw new NotFoundException("Акция не найдена.");
            }

            snapshot.Promotions[index] = Clone(promotion);
            return null;
        }, cancellationToken);

    public async Task DeleteAsync(long promotionId, CancellationToken cancellationToken = default)
    {
        var affectedProductIds = await _store.WriteAsync(snapshot =>
        {
            ValidatePositiveId(promotionId, nameof(promotionId));

            var existing = snapshot.Promotions.SingleOrDefault(x => x.Id == promotionId)
                ?? throw new NotFoundException("Акция не найдена.");

            var affectedIds = snapshot.ProductPromotions
                .Where(x => x.PromotionId == promotionId)
                .Select(x => x.ProductId)
                .Distinct()
                .ToArray();

            snapshot.ProductPromotions.RemoveAll(x => x.PromotionId == promotionId);
            snapshot.Promotions.Remove(existing);
            return affectedIds;
        }, cancellationToken);

        await InvalidateCatalogCacheAsync(affectedProductIds, cancellationToken);
    }

    public Task<IReadOnlyCollection<long>> GetProductIdsAsync(
        long promotionId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => (IReadOnlyCollection<long>)snapshot.ProductPromotions
                .Where(x => x.PromotionId == promotionId)
                .OrderBy(x => x.ProductId)
                .Select(x => x.ProductId)
                .ToArray(),
            cancellationToken);

    public async Task ReplaceProductAssignmentsAsync(
        long promotionId,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        var affectedProductIds = await _store.WriteAsync(snapshot =>
        {
            ValidatePositiveId(promotionId, nameof(promotionId));
            if (snapshot.Promotions.All(x => x.Id != promotionId))
            {
                throw new NotFoundException("Акция не найдена.");
            }

            var normalizedIds = productIds.Distinct().ToArray();
            foreach (var productId in normalizedIds)
            {
                EnsureProduct(snapshot, productId);
            }

            var previousProductIds = snapshot.ProductPromotions
                .Where(x => x.PromotionId == promotionId)
                .Select(x => x.ProductId)
                .ToArray();

            snapshot.ProductPromotions.RemoveAll(x => x.PromotionId == promotionId);
            snapshot.ProductPromotions.AddRange(
                normalizedIds.Select(x => new FileProductPromotionAssignment
                {
                    ProductId = x,
                    PromotionId = promotionId
                }));

            return previousProductIds.Union(normalizedIds).Distinct().ToArray();
        }, cancellationToken);

        await InvalidateCatalogCacheAsync(affectedProductIds, cancellationToken);
    }

    private async Task InvalidateCatalogCacheAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken)
    {
        await _cacheRepository.RemoveAsync(CacheKeys.Products(), cancellationToken);

        if (productIds.Count == 0)
        {
            return;
        }

        var productInfos = await _store.ReadAsync(
            snapshot => snapshot.Products
                .Where(x => productIds.Contains(x.Id))
                .Select(x => new { x.Id, x.CategoryId })
                .ToArray(),
            cancellationToken);

        foreach (var productInfo in productInfos)
        {
            await _cacheRepository.RemoveAsync(CacheKeys.Product(productInfo.Id), cancellationToken);
            await _cacheRepository.RemoveAsync(CacheKeys.ProductsByCategory(productInfo.CategoryId), cancellationToken);
        }
    }
}
