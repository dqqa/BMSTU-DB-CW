using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface ICartService
{
    Task<Cart> GetCartByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<Cart> AddToCartAsync(long userId, long productId, double quantity, CancellationToken cancellationToken = default);

    Task<Cart> RemoveFromCartAsync(long userId, long productId, CancellationToken cancellationToken = default);

    Task<Cart> UpdateCartItemAsync(long userId, long productId, double quantity, CancellationToken cancellationToken = default);

    Task<Cart> ClearCartAsync(long userId, CancellationToken cancellationToken = default);
}
