using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default);

    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);

    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);

    Task DeleteAsync(long productId, CancellationToken cancellationToken = default);
}
