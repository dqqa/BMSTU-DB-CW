using Supermarket.Domain.Entities;
using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class ProductService : IProductService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IClock _clock;
    private readonly IProductRepository _productRepository;

    public ProductService(
        ICategoryRepository categoryRepository,
        IClock clock,
        IProductRepository productRepository)
    {
        _categoryRepository = categoryRepository;
        _clock = clock;
        _productRepository = productRepository;
    }

    public async Task<Product> GetProductByIdAsync(long productId, CancellationToken cancellationToken = default) =>
        await _productRepository.GetByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

    public async Task<IReadOnlyCollection<Product>> GetProductsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(page, pageSize);

        var products = await _productRepository.GetProductsAsync(cancellationToken);
        return SortCatalogProducts(products)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken = default)
    {
        await EnsureCategoryExistsAsync(categoryId, cancellationToken);
        return await _productRepository.GetProductsByCategoryAsync(categoryId, cancellationToken);
    }

    public Task<IReadOnlyCollection<Product>> GetProductsByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        productIds.Count == 0
            ? Task.FromResult<IReadOnlyCollection<Product>>(Array.Empty<Product>())
            : _productRepository.GetByIdsAsync(productIds, cancellationToken);

    public async Task<IReadOnlyCollection<Product>> SearchProductsAsync(
        string query,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = query.Trim();
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            throw new ValidationException("Поисковый запрос не должен быть пустым.");
        }

        if (limit <= 0)
        {
            throw new ValidationException("Лимит поиска должен быть больше нуля.");
        }

        var products = await _productRepository.GetProductsAsync(cancellationToken);
        return SortCatalogProducts(products)
            .Where(x => x.Name.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<Product>> SearchProductsAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = query.Trim();
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            throw new ValidationException("Поисковый запрос не должен быть пустым.");
        }

        ValidatePage(page, pageSize);

        var products = await _productRepository.GetProductsAsync(cancellationToken);
        return SortCatalogProducts(products)
            .Where(x => x.Name.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArray();
    }

    public async Task<Product> CreateProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        await ValidateProductAsync(product, cancellationToken);
        return await _productRepository.AddAsync(product, cancellationToken);
    }

    public async Task<Product> UpdateProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        _ = await GetProductByIdAsync(product.Id, cancellationToken);
        await ValidateProductAsync(product, cancellationToken);
        await _productRepository.UpdateAsync(product, cancellationToken);
        return product;
    }

    public async Task DeleteProductAsync(long productId, CancellationToken cancellationToken = default)
    {
        _ = await GetProductByIdAsync(productId, cancellationToken);
        await _productRepository.DeleteAsync(productId, cancellationToken);
    }

    private async Task ValidateProductAsync(Product product, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(product.Name))
        {
            throw new ValidationException("Название товара обязательно.");
        }

        if (product.Price <= 0)
        {
            throw new ValidationException("Цена товара должна быть больше нуля.");
        }

        if (product.Discount is < 0 or > 100)
        {
            throw new ValidationException("Скидка должна быть в диапазоне от 0 до 100.");
        }

        await EnsureCategoryExistsAsync(product.CategoryId, cancellationToken);
    }

    private async Task EnsureCategoryExistsAsync(long categoryId, CancellationToken cancellationToken)
    {
        _ = await _categoryRepository.GetByIdAsync(categoryId, cancellationToken)
            ?? throw new NotFoundException("Категория не найдена.");
    }

    private static void ValidatePage(int page, int pageSize)
    {
        if (page <= 0 || pageSize <= 0)
        {
            throw new ValidationException("Параметры пагинации должны быть больше нуля.");
        }
    }

    private IOrderedEnumerable<Product> SortCatalogProducts(IEnumerable<Product> products) =>
        products
            .OrderByDescending(x => x.HasActivePromotion(_clock.UtcNow))
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Id);
}
