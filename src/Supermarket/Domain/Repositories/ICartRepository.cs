using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default);

    Task UpdateAsync(Cart cart, CancellationToken cancellationToken = default);

    Task SaveAsync(Cart cart, CancellationToken cancellationToken = default);
}
