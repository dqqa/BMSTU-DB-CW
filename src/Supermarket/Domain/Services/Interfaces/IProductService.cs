using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface IProductService
{
    Task<Product> GetProductByIdAsync(long productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetProductsAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(long categoryId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetProductsByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> SearchProductsAsync(string query, int limit, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> SearchProductsAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Product> CreateProductAsync(Product product, CancellationToken cancellationToken = default);

    Task<Product> UpdateProductAsync(Product product, CancellationToken cancellationToken = default);

    Task DeleteProductAsync(long productId, CancellationToken cancellationToken = default);
}
