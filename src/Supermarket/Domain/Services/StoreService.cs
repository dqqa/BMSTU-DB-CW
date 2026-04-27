using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class StoreService : IStoreService
{
    private readonly IStoreRepository _storeRepository;

    public StoreService(IStoreRepository storeRepository)
    {
        _storeRepository = storeRepository;
    }

    public async Task<Store> GetStoreByIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");

    public async Task<IReadOnlyCollection<Store>> GetStoresAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(page, pageSize);

        var stores = await _storeRepository.GetStoresAsync(cancellationToken);
        return stores
            .OrderBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArray();
    }

    public async Task<Store> CreateStoreAsync(Store store, CancellationToken cancellationToken = default)
    {
        ValidateStore(store);
        return await _storeRepository.AddAsync(store, cancellationToken);
    }

    public async Task<Store> UpdateStoreAsync(Store store, CancellationToken cancellationToken = default)
    {
        _ = await GetStoreByIdAsync(store.Id, cancellationToken);
        ValidateStore(store);
        await _storeRepository.UpdateAsync(store, cancellationToken);
        return store;
    }

    public async Task DeleteStoreAsync(long storeId, CancellationToken cancellationToken = default)
    {
        _ = await GetStoreByIdAsync(storeId, cancellationToken);
        await _storeRepository.DeleteAsync(storeId, cancellationToken);
    }

    private static void ValidateStore(Store store)
    {
        if (string.IsNullOrWhiteSpace(store.Address))
        {
            throw new ValidationException("Адрес магазина обязателен.");
        }

        if (store.Area <= 0)
        {
            throw new ValidationException("Площадь магазина должна быть больше нуля.");
        }
    }

    private static void ValidatePage(int page, int pageSize)
    {
        if (page <= 0 || pageSize <= 0)
        {
            throw new ValidationException("Параметры пагинации должны быть больше нуля.");
        }
    }
}
