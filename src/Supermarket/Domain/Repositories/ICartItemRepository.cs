using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface ICartItemRepository
{
    Task<CartItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CartItem>> GetByCartIdAsync(long cartId, CancellationToken cancellationToken = default);

    Task<CartItem> AddAsync(CartItem item, CancellationToken cancellationToken = default);

    Task UpdateAsync(CartItem item, CancellationToken cancellationToken = default);

    Task DeleteAsync(long productId, long cartId, CancellationToken cancellationToken = default);
}
