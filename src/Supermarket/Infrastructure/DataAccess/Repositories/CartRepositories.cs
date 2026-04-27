using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Entities;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class CartRepository : ICartRepository
{
    private readonly SupermarketDbContext _dbContext;

    public CartRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Cart?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));

        var entity = await _dbContext.Carts
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        ValidateEntity(cart, nameof(cart));

        var entity = cart.ToEntity();
        await _dbContext.Carts.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        entity.Items = [];
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        ValidateEntity(cart, nameof(cart));
        ValidatePositiveId(cart.Id, nameof(cart.Id));

        var entity = await _dbContext.Carts
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == cart.Id, cancellationToken)
            ?? throw new NotFoundException("Корзина не найдена.");

        entity.UserId = cart.UserId;
        entity.CreatedAtUtc = cart.CreatedAtUtc;
        await SyncCartItemsAsync(entity, cart.Items, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task SaveAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        ValidateEntity(cart, nameof(cart));

        var entity = await _dbContext.Carts
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.UserId == cart.UserId, cancellationToken);

        if (entity is null)
        {
            entity = cart.ToEntity();
            await _dbContext.Carts.AddAsync(entity, cancellationToken);
            await SaveChangesAsync(_dbContext, cancellationToken);
            await _dbContext.Entry(entity).Collection(x => x.Items).LoadAsync(cancellationToken);
        }
        else
        {
            entity.CreatedAtUtc = cart.CreatedAtUtc;
        }

        await SyncCartItemsAsync(entity, cart.Items, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    private async Task SyncCartItemsAsync(
        CartEntity cartEntity,
        IEnumerable<CartItem> items,
        CancellationToken cancellationToken)
    {
        var requestedItems = items.ToArray();
        var requestedProductIds = requestedItems.Select(x => x.ProductId).ToHashSet();

        var existingItems = cartEntity.Items.ToList();
        foreach (var existingItem in existingItems.Where(x => !requestedProductIds.Contains(x.ProductId)))
        {
            _dbContext.CartItems.Remove(existingItem);
        }

        foreach (var item in requestedItems)
        {
            var existingItem = cartEntity.Items.SingleOrDefault(x => x.ProductId == item.ProductId);
            if (existingItem is null)
            {
                await _dbContext.CartItems.AddAsync(
                    new CartItemEntity
                    {
                        CartId = cartEntity.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity
                    },
                    cancellationToken);

                continue;
            }

            existingItem.Quantity = item.Quantity;
        }
    }
}

public sealed class CartItemRepository : ICartItemRepository
{
    private readonly SupermarketDbContext _dbContext;

    public CartItemRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CartItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(itemId, nameof(itemId));

        var entity = await _dbContext.CartItems
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == itemId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<CartItem>> GetByCartIdAsync(long cartId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(cartId, nameof(cartId));

        return await _dbContext.CartItems
            .AsNoTracking()
            .Where(x => x.CartId == cartId)
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<CartItem> AddAsync(CartItem item, CancellationToken cancellationToken = default)
    {
        ValidateEntity(item, nameof(item));

        var entity = item.ToEntity();
        await _dbContext.CartItems.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(CartItem item, CancellationToken cancellationToken = default)
    {
        ValidateEntity(item, nameof(item));
        ValidatePositiveId(item.Id, nameof(item.Id));

        var entity = await _dbContext.CartItems.SingleOrDefaultAsync(x => x.Id == item.Id, cancellationToken)
            ?? throw new NotFoundException("Позиция корзины не найдена.");

        entity.CartId = item.CartId;
        entity.ProductId = item.ProductId;
        entity.Quantity = item.Quantity;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long productId, long cartId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(productId, nameof(productId));
        ValidatePositiveId(cartId, nameof(cartId));

        var entity = await _dbContext.CartItems.SingleOrDefaultAsync(
            x => x.ProductId == productId && x.CartId == cartId,
            cancellationToken) ?? throw new NotFoundException("Позиция корзины не найдена.");

        _dbContext.CartItems.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
