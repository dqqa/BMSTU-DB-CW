using Supermarket.Domain.Entities;
using Supermarket.Domain.Repositories;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class CachedCartRepository : ICartRepository
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(15);
    private readonly ICartRepository _inner;
    private readonly ICacheRepository _cache;

    public CachedCartRepository(ICartRepository inner, ICacheRepository cache)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<Cart?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.Cart(userId);
        var cached = await _cache.GetAsync<Cart>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var cart = await _inner.GetByUserIdAsync(userId, cancellationToken);
        if (cart is not null)
        {
            await _cache.SetAsync(cacheKey, cart, CacheLifetime, cancellationToken);
        }

        return cart;
    }

    public async Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        var created = await _inner.AddAsync(cart, cancellationToken);
        await _cache.SetAsync(CacheKeys.Cart(created.UserId), created, CacheLifetime, cancellationToken);
        return created;
    }

    public async Task UpdateAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        await _inner.UpdateAsync(cart, cancellationToken);
        await _cache.RemoveAsync(CacheKeys.Cart(cart.UserId), cancellationToken);
    }

    public async Task SaveAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        await _inner.SaveAsync(cart, cancellationToken);
        await _cache.RemoveAsync(CacheKeys.Cart(cart.UserId), cancellationToken);
    }
}
