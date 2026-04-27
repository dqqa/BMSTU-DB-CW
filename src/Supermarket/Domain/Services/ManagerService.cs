using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class ManagerService : IManagerService
{
    private readonly IManagerRepository _managerRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly IUserRepository _userRepository;

    public ManagerService(
        IManagerRepository managerRepository,
        IStoreRepository storeRepository,
        IUserRepository userRepository)
    {
        _managerRepository = managerRepository;
        _storeRepository = storeRepository;
        _userRepository = userRepository;
    }

    public async Task<Manager> GetManagerByIdAsync(long managerId, CancellationToken cancellationToken = default) =>
        await _managerRepository.GetByIdAsync(managerId, cancellationToken)
            ?? throw new NotFoundException("Менеджер не найден.");

    public async Task<IReadOnlyCollection<Manager>> GetManagersByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");

        return await _managerRepository.GetByStoreIdAsync(storeId, cancellationToken);
    }

    public async Task<Manager> CreateManagerAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        await ValidateManagerAsync(manager, cancellationToken);
        if (manager.HiredAtUtc == default)
        {
            manager.HiredAtUtc = DateTime.UtcNow;
        }

        return await _managerRepository.AddAsync(manager, cancellationToken);
    }

    public async Task<Manager> UpdateManagerAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        _ = await GetManagerByIdAsync(manager.Id, cancellationToken);
        await ValidateManagerAsync(manager, cancellationToken);
        await _managerRepository.UpdateAsync(manager, cancellationToken);
        return manager;
    }

    private async Task ValidateManagerAsync(Manager manager, CancellationToken cancellationToken)
    {
        _ = await _userRepository.GetByIdAsync(manager.UserId, cancellationToken)
            ?? throw new NotFoundException("Пользователь менеджера не найден.");

        _ = await _storeRepository.GetByIdAsync(manager.StoreId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");
    }
}
