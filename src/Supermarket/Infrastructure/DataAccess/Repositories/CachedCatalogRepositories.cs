using Supermarket.Domain.Entities;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class CachedCategoryRepository : ICategoryRepository
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(10);
    private readonly ICategoryRepository _inner;
    private readonly ICacheRepository _cache;

    public CachedCategoryRepository(ICategoryRepository inner, ICacheRepository cache)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<Category?> GetByIdAsync(long categoryId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.Category(categoryId);
        var cached = await _cache.GetAsync<Category>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var category = await _inner.GetByIdAsync(categoryId, cancellationToken);
        if (category is not null)
        {
            await _cache.SetAsync(cacheKey, category, CacheLifetime, cancellationToken);
        }

        return category;
    }

    public async Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.Categories();
        var cached = await _cache.GetAsync<Category[]>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var categories = await _inner.GetCategoriesAsync(cancellationToken);
        await _cache.SetAsync(cacheKey, categories.ToArray(), CacheLifetime, cancellationToken);
        return categories;
    }

    public async Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        var created = await _inner.AddAsync(category, cancellationToken);
        await InvalidateCategoryAsync(created.Id, cancellationToken);
        return created;
    }

    public async Task UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        await _inner.UpdateAsync(category, cancellationToken);
        await InvalidateCategoryAsync(category.Id, cancellationToken);
    }

    public async Task DeleteAsync(long categoryId, CancellationToken cancellationToken = default)
    {
        await _inner.DeleteAsync(categoryId, cancellationToken);
        await InvalidateCategoryAsync(categoryId, cancellationToken);
    }

    private async Task InvalidateCategoryAsync(long categoryId, CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(CacheKeys.Category(categoryId), cancellationToken);
        await _cache.RemoveAsync(CacheKeys.Categories(), cancellationToken);
    }
}

public sealed class CachedProductRepository : IProductRepository
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);
    private readonly IProductRepository _inner;
    private readonly ICacheRepository _cache;

    public CachedProductRepository(IProductRepository inner, ICacheRepository cache)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.Product(productId);
        var cached = await _cache.GetAsync<Product>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var product = await _inner.GetByIdAsync(productId, cancellationToken);
        if (product is not null)
        {
            await _cache.SetAsync(cacheKey, product, CacheLifetime, cancellationToken);
        }

        return product;
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.Products();
        var cached = await _cache.GetAsync<Product[]>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var products = await _inner.GetProductsAsync(cancellationToken);
        await _cache.SetAsync(cacheKey, products.ToArray(), CacheLifetime, cancellationToken);
        return products;
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.ProductsByCategory(categoryId);
        var cached = await _cache.GetAsync<Product[]>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var products = await _inner.GetProductsByCategoryAsync(categoryId, cancellationToken);
        await _cache.SetAsync(cacheKey, products.ToArray(), CacheLifetime, cancellationToken);
        return products;
    }

    public Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        _inner.GetByIdsAsync(productIds, cancellationToken);

    public async Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        var created = await _inner.AddAsync(product, cancellationToken);
        await InvalidateProductAsync(created.Id, created.CategoryId, null, cancellationToken);
        return created;
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        var existing = await _inner.GetByIdAsync(product.Id, cancellationToken);
        await _inner.UpdateAsync(product, cancellationToken);
        await InvalidateProductAsync(product.Id, product.CategoryId, existing?.CategoryId, cancellationToken);
    }

    public async Task DeleteAsync(long productId, CancellationToken cancellationToken = default)
    {
        var existing = await _inner.GetByIdAsync(productId, cancellationToken);
        await _inner.DeleteAsync(productId, cancellationToken);
        await InvalidateProductAsync(productId, existing?.CategoryId, null, cancellationToken);
    }

    private async Task InvalidateProductAsync(
        long productId,
        long? categoryId,
        long? previousCategoryId,
        CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(CacheKeys.Product(productId), cancellationToken);
        await _cache.RemoveAsync(CacheKeys.Products(), cancellationToken);

        if (categoryId.HasValue)
        {
            await _cache.RemoveAsync(CacheKeys.ProductsByCategory(categoryId.Value), cancellationToken);
        }

        if (previousCategoryId.HasValue && previousCategoryId != categoryId)
        {
            await _cache.RemoveAsync(CacheKeys.ProductsByCategory(previousCategoryId.Value), cancellationToken);
        }
    }
}

public sealed class CachedStoreProductRepository : IStoreProductRepository
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);
    private readonly IStoreProductRepository _inner;
    private readonly ICacheRepository _cache;

    public CachedStoreProductRepository(IStoreProductRepository inner, ICacheRepository cache)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<StoreProduct?> GetStoreProductAsync(
        long storeId,
        long productId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.StoreProduct(storeId, productId);
        var cached = await _cache.GetAsync<StoreProduct>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var storeProduct = await _inner.GetStoreProductAsync(storeId, productId, cancellationToken);
        if (storeProduct is not null)
        {
            await _cache.SetAsync(cacheKey, storeProduct, CacheLifetime, cancellationToken);
        }

        return storeProduct;
    }

    public async Task<IReadOnlyCollection<StoreProduct>> GetProductsByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.StoreProductsByStore(storeId);
        var cached = await _cache.GetAsync<StoreProduct[]>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var items = await _inner.GetProductsByStoreAsync(storeId, cancellationToken);
        await _cache.SetAsync(cacheKey, items.ToArray(), CacheLifetime, cancellationToken);
        return items;
    }

    public async Task<IReadOnlyCollection<StoreProduct>> GetStoresByProductAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.StoreProductsByProduct(productId);
        var cached = await _cache.GetAsync<StoreProduct[]>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var items = await _inner.GetStoresByProductAsync(productId, cancellationToken);
        await _cache.SetAsync(cacheKey, items.ToArray(), CacheLifetime, cancellationToken);
        return items;
    }

    public Task<IReadOnlyCollection<StoreProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        _inner.GetByProductIdsAsync(productIds, cancellationToken);

    public async Task<StoreProduct> AddAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default)
    {
        var created = await _inner.AddAsync(storeProduct, cancellationToken);
        await InvalidateStoreProductAsync(created.StoreId, created.ProductId, cancellationToken);
        return created;
    }

    public async Task UpdateAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default)
    {
        await _inner.UpdateAsync(storeProduct, cancellationToken);
        await InvalidateStoreProductAsync(storeProduct.StoreId, storeProduct.ProductId, cancellationToken);
    }

    public async Task DeleteAsync(long storeId, long productId, CancellationToken cancellationToken = default)
    {
        await _inner.DeleteAsync(storeId, productId, cancellationToken);
        await InvalidateStoreProductAsync(storeId, productId, cancellationToken);
    }

    public async Task DecreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default)
    {
        await _inner.DecreaseQuantitiesAsync(storeId, items, cancellationToken);
        await InvalidateStoreProductsAsync(storeId, items, cancellationToken);
    }

    public async Task IncreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default)
    {
        await _inner.IncreaseQuantitiesAsync(storeId, items, cancellationToken);
        await InvalidateStoreProductsAsync(storeId, items, cancellationToken);
    }

    private async Task InvalidateStoreProductsAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            await InvalidateStoreProductAsync(storeId, item.ProductId, cancellationToken);
        }
    }

    private async Task InvalidateStoreProductAsync(long storeId, long productId, CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(CacheKeys.StoreProduct(storeId, productId), cancellationToken);
        await _cache.RemoveAsync(CacheKeys.StoreProductsByStore(storeId), cancellationToken);
        await _cache.RemoveAsync(CacheKeys.StoreProductsByProduct(productId), cancellationToken);
    }
}
