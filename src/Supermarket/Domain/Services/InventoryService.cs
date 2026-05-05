using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly IProductRepository _productRepository;
    private readonly IStoreProductRepository _storeProductRepository;
    private readonly IStoreRepository _storeRepository;

    public InventoryService(
        IProductRepository productRepository,
        IStoreProductRepository storeProductRepository,
        IStoreRepository storeRepository)
    {
        _productRepository = productRepository;
        _storeProductRepository = storeProductRepository;
        _storeRepository = storeRepository;
    }

    public async Task<IReadOnlyCollection<StoreProduct>> GetStoreInventoryAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        await EnsureStoreExistsAsync(storeId, cancellationToken);
        return await _storeProductRepository.GetProductsByStoreAsync(storeId, cancellationToken);
    }

    public async Task<StoreProduct> UpsertInventoryItemAsync(
        long storeId,
        long productId,
        double quantity,
        CancellationToken cancellationToken = default)
    {
        if (quantity < 0)
        {
            throw new ValidationException("Количество не может быть отрицательным.");
        }

        await EnsureStoreExistsAsync(storeId, cancellationToken);
        _ = await _productRepository.GetByIdAsync(productId, cancellationToken)
            ?? throw new NotFoundException("Товар не найден.");

        var existing = await _storeProductRepository.GetStoreProductAsync(storeId, productId, cancellationToken);
        if (existing is null)
        {
            return await _storeProductRepository.AddAsync(
                new StoreProduct
                {
                    StoreId = storeId,
                    ProductId = productId,
                    Quantity = quantity
                },
                cancellationToken);
        }

        existing.Quantity = quantity;
        await _storeProductRepository.UpdateAsync(existing, cancellationToken);
        return existing;
    }

    public async Task DeleteInventoryItemAsync(long storeId, long productId, CancellationToken cancellationToken = default)
    {
        await EnsureStoreExistsAsync(storeId, cancellationToken);
        _ = await _storeProductRepository.GetStoreProductAsync(storeId, productId, cancellationToken)
            ?? throw new NotFoundException("Позиция остатков не найдена.");

        await _storeProductRepository.DeleteAsync(storeId, productId, cancellationToken);
    }

    private async Task EnsureStoreExistsAsync(long storeId, CancellationToken cancellationToken)
    {
        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");
    }
}
