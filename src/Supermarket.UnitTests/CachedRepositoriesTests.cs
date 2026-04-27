using Supermarket.Domain.Entities;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class CachedRepositoriesTests
{
    [Fact]
    public async Task CachedProductRepository_GetByIdAsync_UsesCacheAfterFirstRead()
    {
        var inner = new CountingProductRepository(
            [
                new Product
                {
                    Id = 1,
                    CategoryId = 10,
                    Name = "Молоко",
                    Price = 100m,
                    Units = "шт"
                }
            ]);
        var repository = new CachedProductRepository(inner, new InMemoryCacheRepository());

        var first = await repository.GetByIdAsync(1);
        var second = await repository.GetByIdAsync(1);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(1, inner.GetByIdCalls);
    }

    [Fact]
    public async Task CachedProductRepository_UpdateAsync_InvalidatesCategoryCaches()
    {
        var inner = new CountingProductRepository(
            [
                new Product
                {
                    Id = 1,
                    CategoryId = 10,
                    Name = "Молоко",
                    Price = 100m,
                    Units = "шт"
                }
            ]);
        var repository = new CachedProductRepository(inner, new InMemoryCacheRepository());

        var beforeUpdate = await repository.GetProductsByCategoryAsync(10);
        Assert.Single(beforeUpdate);

        await repository.UpdateAsync(
            new Product
            {
                Id = 1,
                CategoryId = 20,
                Name = "Молоко 2.0",
                Price = 120m,
                Units = "шт"
            });

        var oldCategoryProducts = await repository.GetProductsByCategoryAsync(10);
        var newCategoryProducts = await repository.GetProductsByCategoryAsync(20);

        Assert.Empty(oldCategoryProducts);
        Assert.Single(newCategoryProducts);
        Assert.Equal(2, inner.GetByCategoryCalls[10]);
        Assert.Equal(1, inner.GetByCategoryCalls[20]);
    }

    [Fact]
    public async Task CachedReviewRepository_DeleteAsync_InvalidatesProductCache()
    {
        var inner = new CountingReviewRepository(
            [
                new Review
                {
                    Id = 1,
                    UserId = 5,
                    ProductId = 10,
                    Text = "Хорошо",
                    Rating = 5,
                    CreatedAtUtc = DateTime.UtcNow
                }
            ]);
        var repository = new CachedReviewRepository(inner, new InMemoryCacheRepository());

        var first = await repository.GetByProductIdAsync(10);
        Assert.Single(first);

        await repository.DeleteAsync(1);

        var second = await repository.GetByProductIdAsync(10);

        Assert.Empty(second);
        Assert.Equal(2, inner.GetByProductCalls);
    }

    [Fact]
    public async Task CachedCartRepository_SaveAsync_InvalidatesCachedCart()
    {
        var inner = new CountingCartRepository(
            [
                new Cart
                {
                    Id = 1,
                    UserId = 7,
                    CreatedAtUtc = DateTime.UtcNow,
                    Items = [new CartItem { CartId = 1, ProductId = 100, Quantity = 1 }]
                }
            ]);
        var repository = new CachedCartRepository(inner, new InMemoryCacheRepository());

        var first = await repository.GetByUserIdAsync(7);
        Assert.NotNull(first);
        Assert.Single(first!.Items);

        await repository.SaveAsync(
            new Cart
            {
                Id = 1,
                UserId = 7,
                CreatedAtUtc = first.CreatedAtUtc,
                Items = [new CartItem { CartId = 1, ProductId = 100, Quantity = 3 }]
            });

        var second = await repository.GetByUserIdAsync(7);

        Assert.NotNull(second);
        Assert.Single(second!.Items);
        Assert.Equal(3, second.Items[0].Quantity);
        Assert.Equal(2, inner.GetByUserIdCalls);
    }

    private sealed class CountingProductRepository : IProductRepository
    {
        private readonly InMemoryProductRepository _inner;

        public CountingProductRepository(IEnumerable<Product> products)
        {
            _inner = new InMemoryProductRepository(products);
        }

        public int GetByIdCalls { get; private set; }

        public Dictionary<long, int> GetByCategoryCalls { get; } = [];

        public Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken = default)
        {
            GetByIdCalls++;
            return _inner.GetByIdAsync(productId, cancellationToken);
        }

        public Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default) =>
            _inner.GetProductsAsync(cancellationToken);

        public Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
            long categoryId,
            CancellationToken cancellationToken = default)
        {
            GetByCategoryCalls[categoryId] = GetByCategoryCalls.GetValueOrDefault(categoryId) + 1;
            return _inner.GetProductsByCategoryAsync(categoryId, cancellationToken);
        }

        public Task<IReadOnlyCollection<Product>> GetByIdsAsync(
            IReadOnlyCollection<long> productIds,
            CancellationToken cancellationToken = default) =>
            _inner.GetByIdsAsync(productIds, cancellationToken);

        public Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default) =>
            _inner.AddAsync(product, cancellationToken);

        public Task UpdateAsync(Product product, CancellationToken cancellationToken = default) =>
            _inner.UpdateAsync(product, cancellationToken);

        public Task DeleteAsync(long productId, CancellationToken cancellationToken = default) =>
            _inner.DeleteAsync(productId, cancellationToken);
    }

    private sealed class CountingReviewRepository : IReviewRepository
    {
        private readonly InMemoryReviewRepository _inner;

        public CountingReviewRepository(IEnumerable<Review> reviews)
        {
            _inner = new InMemoryReviewRepository(reviews);
        }

        public int GetByProductCalls { get; private set; }

        public Task<Review?> GetByIdAsync(long reviewId, CancellationToken cancellationToken = default) =>
            _inner.GetByIdAsync(reviewId, cancellationToken);

        public Task<IReadOnlyCollection<Review>> GetByProductIdAsync(
            long productId,
            CancellationToken cancellationToken = default)
        {
            GetByProductCalls++;
            return _inner.GetByProductIdAsync(productId, cancellationToken);
        }

        public Task<Review?> GetByUserAndProductAsync(
            long userId,
            long productId,
            CancellationToken cancellationToken = default) =>
            _inner.GetByUserAndProductAsync(userId, productId, cancellationToken);

        public Task<Review> AddAsync(Review review, CancellationToken cancellationToken = default) =>
            _inner.AddAsync(review, cancellationToken);

        public Task UpdateAsync(Review review, CancellationToken cancellationToken = default) =>
            _inner.UpdateAsync(review, cancellationToken);

        public Task DeleteAsync(long reviewId, CancellationToken cancellationToken = default) =>
            _inner.DeleteAsync(reviewId, cancellationToken);
    }

    private sealed class CountingCartRepository : ICartRepository
    {
        private readonly InMemoryCartRepository _inner;

        public CountingCartRepository(IEnumerable<Cart> carts)
        {
            _inner = new InMemoryCartRepository(carts);
        }

        public int GetByUserIdCalls { get; private set; }

        public Task<Cart?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
        {
            GetByUserIdCalls++;
            return _inner.GetByUserIdAsync(userId, cancellationToken);
        }

        public Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default) =>
            _inner.AddAsync(cart, cancellationToken);

        public Task UpdateAsync(Cart cart, CancellationToken cancellationToken = default) =>
            _inner.UpdateAsync(cart, cancellationToken);

        public Task SaveAsync(Cart cart, CancellationToken cancellationToken = default) =>
            _inner.SaveAsync(cart, cancellationToken);
    }
}
