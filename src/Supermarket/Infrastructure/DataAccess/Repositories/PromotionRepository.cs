using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Entities;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class PromotionRepository : IPromotionRepository
{
    private readonly ICacheRepository _cacheRepository;
    private readonly SupermarketDbContext _dbContext;

    public PromotionRepository(SupermarketDbContext dbContext, ICacheRepository cacheRepository)
    {
        _dbContext = dbContext;
        _cacheRepository = cacheRepository;
    }

    public async Task<Promotion?> GetByIdAsync(long promotionId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(promotionId, nameof(promotionId));

        var entity = await _dbContext.Promotions
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == promotionId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Promotions
            .AsNoTracking()
            .OrderByDescending(x => x.StartsAtUtc)
            .ThenBy(x => x.Name)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Promotion>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(productId, nameof(productId));

        return await _dbContext.ProductPromotions
            .AsNoTracking()
            .Where(x => x.ProductId == productId)
            .Select(x => x.Promotion!)
            .OrderByDescending(x => x.StartsAtUtc)
            .ThenBy(x => x.Name)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Promotion> AddAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        ValidateEntity(promotion, nameof(promotion));
        ValidateRequired(promotion.Name, nameof(promotion.Name));
        ValidateRequired(promotion.BadgeText, nameof(promotion.BadgeText));

        var entity = promotion.ToEntity();
        await _dbContext.Promotions.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        ValidateEntity(promotion, nameof(promotion));
        ValidatePositiveId(promotion.Id, nameof(promotion.Id));

        var entity = await _dbContext.Promotions.SingleOrDefaultAsync(x => x.Id == promotion.Id, cancellationToken)
            ?? throw new NotFoundException("Акция не найдена.");

        entity.Name = promotion.Name;
        entity.Description = promotion.Description;
        entity.BadgeText = promotion.BadgeText;
        entity.StartsAtUtc = promotion.StartsAtUtc;
        entity.EndsAtUtc = promotion.EndsAtUtc;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long promotionId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(promotionId, nameof(promotionId));

        var entity = await _dbContext.Promotions
            .Include(x => x.Products)
            .SingleOrDefaultAsync(x => x.Id == promotionId, cancellationToken)
            ?? throw new NotFoundException("Акция не найдена.");

        var affectedProductIds = entity.Products.Select(x => x.ProductId).Distinct().ToArray();
        _dbContext.Promotions.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
        await InvalidateCatalogCacheAsync(affectedProductIds, cancellationToken);
    }

    public async Task<IReadOnlyCollection<long>> GetProductIdsAsync(
        long promotionId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(promotionId, nameof(promotionId));

        return await _dbContext.ProductPromotions
            .AsNoTracking()
            .Where(x => x.PromotionId == promotionId)
            .OrderBy(x => x.ProductId)
            .Select(x => x.ProductId)
            .ToArrayAsync(cancellationToken);
    }

    public async Task ReplaceProductAssignmentsAsync(
        long promotionId,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(promotionId, nameof(promotionId));

        var promotion = await _dbContext.Promotions
            .Include(x => x.Products)
            .SingleOrDefaultAsync(x => x.Id == promotionId, cancellationToken)
            ?? throw new NotFoundException("Акция не найдена.");

        var normalizedIds = productIds.Distinct().ToArray();
        var existingProductIds = promotion.Products.Select(x => x.ProductId).ToHashSet();

        var linksToRemove = promotion.Products
            .Where(x => !normalizedIds.Contains(x.ProductId))
            .ToArray();

        _dbContext.ProductPromotions.RemoveRange(linksToRemove);

        foreach (var productId in normalizedIds.Where(x => !existingProductIds.Contains(x)))
        {
            await _dbContext.ProductPromotions.AddAsync(
                new ProductPromotionEntity
                {
                    ProductId = productId,
                    PromotionId = promotionId
                },
                cancellationToken);
        }

        await SaveChangesAsync(_dbContext, cancellationToken);
        await InvalidateCatalogCacheAsync(existingProductIds.Union(normalizedIds).ToArray(), cancellationToken);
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

        var productInfos = await _dbContext.Products
            .AsNoTracking()
            .Where(x => productIds.Contains(x.Id))
            .Select(x => new { x.Id, x.CategoryId })
            .ToArrayAsync(cancellationToken);

        foreach (var productInfo in productInfos)
        {
            await _cacheRepository.RemoveAsync(CacheKeys.Product(productInfo.Id), cancellationToken);
            await _cacheRepository.RemoveAsync(CacheKeys.ProductsByCategory(productInfo.CategoryId), cancellationToken);
        }
    }
}
