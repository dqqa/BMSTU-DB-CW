using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly SupermarketDbContext _dbContext;

    public CategoryRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Category?> GetByIdAsync(long categoryId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(categoryId, nameof(categoryId));

        var entity = await _dbContext.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == categoryId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);

    public async Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        ValidateEntity(category, nameof(category));
        ValidateRequired(category.Name, nameof(category.Name));

        var entity = category.ToEntity();
        await _dbContext.Categories.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        ValidateEntity(category, nameof(category));
        ValidatePositiveId(category.Id, nameof(category.Id));
        ValidateRequired(category.Name, nameof(category.Name));

        var entity = await _dbContext.Categories.SingleOrDefaultAsync(x => x.Id == category.Id, cancellationToken)
            ?? throw new NotFoundException("Категория не найдена.");

        entity.Name = category.Name;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long categoryId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(categoryId, nameof(categoryId));

        var entity = await _dbContext.Categories.SingleOrDefaultAsync(x => x.Id == categoryId, cancellationToken)
            ?? throw new NotFoundException("Категория не найдена.");

        _dbContext.Categories.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}

public sealed class StoreRepository : IStoreRepository
{
    private readonly SupermarketDbContext _dbContext;

    public StoreRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Store?> GetByIdAsync(long storeId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        var entity = await _dbContext.Stores
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == storeId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Store>> GetStoresAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Stores
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);

    public Task<IReadOnlyCollection<Store>> GetAllAsync(CancellationToken cancellationToken = default) =>
        GetStoresAsync(cancellationToken);

    public async Task<Store> AddAsync(Store store, CancellationToken cancellationToken = default)
    {
        ValidateEntity(store, nameof(store));
        ValidateRequired(store.Address, nameof(store.Address));

        var entity = store.ToEntity();
        await _dbContext.Stores.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Store store, CancellationToken cancellationToken = default)
    {
        ValidateEntity(store, nameof(store));
        ValidatePositiveId(store.Id, nameof(store.Id));

        var entity = await _dbContext.Stores.SingleOrDefaultAsync(x => x.Id == store.Id, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");

        entity.Address = store.Address;
        entity.Area = store.Area;
        entity.PhoneNumber = store.PhoneNumber;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long storeId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        var entity = await _dbContext.Stores.SingleOrDefaultAsync(x => x.Id == storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");

        _dbContext.Stores.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}

public sealed class ProductRepository : IProductRepository
{
    private readonly SupermarketDbContext _dbContext;

    public ProductRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(productId, nameof(productId));

        var entity = await _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Promotions)
            .ThenInclude(x => x.Promotion)
            .SingleOrDefaultAsync(x => x.Id == productId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Promotions)
            .ThenInclude(x => x.Promotion)
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(categoryId, nameof(categoryId));

        return await _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Promotions)
            .ThenInclude(x => x.Promotion)
            .Where(x => x.CategoryId == categoryId)
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        if (productIds.Count == 0)
        {
            return [];
        }

        return await _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Promotions)
            .ThenInclude(x => x.Promotion)
            .Where(x => productIds.Contains(x.Id))
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        ValidateEntity(product, nameof(product));
        ValidateRequired(product.Name, nameof(product.Name));

        var entity = product.ToEntity();
        await _dbContext.Products.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        ValidateEntity(product, nameof(product));
        ValidatePositiveId(product.Id, nameof(product.Id));

        var entity = await _dbContext.Products.SingleOrDefaultAsync(x => x.Id == product.Id, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        entity.CategoryId = product.CategoryId;
        entity.Name = product.Name;
        entity.Price = product.Price;
        entity.Units = product.Units;
        entity.Discount = product.Discount;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long productId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(productId, nameof(productId));

        var entity = await _dbContext.Products.SingleOrDefaultAsync(x => x.Id == productId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        _dbContext.Products.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}

public sealed class StoreProductRepository : IStoreProductRepository
{
    private readonly SupermarketDbContext _dbContext;

    public StoreProductRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StoreProduct?> GetStoreProductAsync(
        long storeId,
        long productId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));
        ValidatePositiveId(productId, nameof(productId));

        var entity = await _dbContext.StoreProducts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.StoreId == storeId && x.ProductId == productId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<StoreProduct>> GetProductsByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        return await _dbContext.StoreProducts
            .AsNoTracking()
            .Where(x => x.StoreId == storeId)
            .OrderBy(x => x.ProductId)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<StoreProduct>> GetStoresByProductAsync(
        long productId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(productId, nameof(productId));

        return await _dbContext.StoreProducts
            .AsNoTracking()
            .Where(x => x.ProductId == productId)
            .OrderBy(x => x.StoreId)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<StoreProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        if (productIds.Count == 0)
        {
            return [];
        }

        return await _dbContext.StoreProducts
            .AsNoTracking()
            .Where(x => productIds.Contains(x.ProductId))
            .OrderBy(x => x.StoreId)
            .ThenBy(x => x.ProductId)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<StoreProduct> AddAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default)
    {
        ValidateEntity(storeProduct, nameof(storeProduct));

        var entity = storeProduct.ToEntity();
        await _dbContext.StoreProducts.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default)
    {
        ValidateEntity(storeProduct, nameof(storeProduct));

        var entity = await _dbContext.StoreProducts.SingleOrDefaultAsync(
            x => x.StoreId == storeProduct.StoreId && x.ProductId == storeProduct.ProductId,
            cancellationToken) ?? throw new NotFoundException("Остаток товара в магазине не найден.");

        entity.Quantity = storeProduct.Quantity;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long storeId, long productId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));
        ValidatePositiveId(productId, nameof(productId));

        var entity = await _dbContext.StoreProducts.SingleOrDefaultAsync(
            x => x.StoreId == storeId && x.ProductId == productId,
            cancellationToken) ?? throw new NotFoundException("Остаток товара в магазине не найден.");

        _dbContext.StoreProducts.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DecreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        foreach (var item in items)
        {
            var entity = await _dbContext.StoreProducts.SingleOrDefaultAsync(
                x => x.StoreId == storeId && x.ProductId == item.ProductId,
                cancellationToken) ?? throw new NotFoundException("Остаток товара в магазине не найден.");

            if (entity.Quantity < item.Quantity)
            {
                throw new ValidationException("Недостаточно товара на складе магазина.");
            }

            entity.Quantity -= item.Quantity;
        }

        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task IncreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        foreach (var item in items)
        {
            var entity = await _dbContext.StoreProducts.SingleOrDefaultAsync(
                x => x.StoreId == storeId && x.ProductId == item.ProductId,
                cancellationToken) ?? throw new NotFoundException("Остаток товара в магазине не найден.");

            entity.Quantity += item.Quantity;
        }

        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
