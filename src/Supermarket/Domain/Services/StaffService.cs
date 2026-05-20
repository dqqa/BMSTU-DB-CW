using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class StaffService : IStaffService
{
    private readonly ICourierRepository _courierRepository;
    private readonly IManagerRepository _managerRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly IUserRepository _userRepository;

    public StaffService(
        ICourierRepository courierRepository,
        IManagerRepository managerRepository,
        IStoreRepository storeRepository,
        IUserRepository userRepository)
    {
        _courierRepository = courierRepository;
        _managerRepository = managerRepository;
        _storeRepository = storeRepository;
        _userRepository = userRepository;
    }

    public async Task<UserActorState> GetUserActorStateByIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");
        var manager = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        var courier = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);
        return new UserActorState(user, manager, courier);
    }

    public async Task<UserProfileDto> GetUserProfileByLoginAsync(string login, CancellationToken cancellationToken = default)
    {
        var normalizedLogin = NormalizeRequired(login, "Логин пользователя обязателен.");
        var user = await _userRepository.GetByLoginAsync(normalizedLogin, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");
        var manager = await _managerRepository.GetByUserIdAsync(user.Id, cancellationToken);
        var courier = await _courierRepository.GetByUserIdAsync(user.Id, cancellationToken);
        return Map(user, manager, courier);
    }

    public Task<IReadOnlyCollection<Manager>> GetManagersByStoreAsync(long storeId, CancellationToken cancellationToken = default) =>
        _managerRepository.GetByStoreIdAsync(storeId, cancellationToken);

    public Task<IReadOnlyCollection<Courier>> GetCouriersAsync(CancellationToken cancellationToken = default) =>
        _courierRepository.GetCouriersAsync(cancellationToken);

    public async Task SetGuestRoleAsync(long userId, CancellationToken cancellationToken = default)
    {
        await RemoveStaffProfilesAsync(userId, cancellationToken);
        await UpdateSystemRoleAsync(userId, UserRole.Guest, cancellationToken);
    }

    public async Task SetCustomerRoleAsync(long userId, CancellationToken cancellationToken = default)
    {
        await RemoveStaffProfilesAsync(userId, cancellationToken);
        await UpdateSystemRoleAsync(userId, UserRole.User, cancellationToken);
    }

    public async Task SetAdministratorRoleAsync(long userId, CancellationToken cancellationToken = default)
    {
        await RemoveStaffProfilesAsync(userId, cancellationToken);
        await UpdateSystemRoleAsync(userId, UserRole.Administrator, cancellationToken);
    }

    public async Task<Manager> SetManagerRoleAsync(long userId, long storeId, CancellationToken cancellationToken = default)
    {
        await EnsureUserExistsAsync(userId, cancellationToken);
        _ = await _storeRepository.GetByIdAsync(storeId, cancellationToken)
            ?? throw new NotFoundException("Магазин не найден.");

        var courier = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);
        if (courier is not null)
        {
            await _courierRepository.DeleteAsync(courier.Id, cancellationToken);
        }

        await UpdateSystemRoleAsync(userId, UserRole.Manager, cancellationToken);

        var existingManager = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existingManager is null)
        {
            return await _managerRepository.AddAsync(
                new Manager
                {
                    UserId = userId,
                    StoreId = storeId,
                    HiredAtUtc = DateTime.UtcNow
                },
                cancellationToken);
        }

        existingManager.StoreId = storeId;
        await _managerRepository.UpdateAsync(existingManager, cancellationToken);
        return existingManager;
    }

    public async Task<Courier> SetCourierRoleAsync(long userId, CancellationToken cancellationToken = default)
    {
        await EnsureUserExistsAsync(userId, cancellationToken);

        var manager = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        if (manager is not null)
        {
            await _managerRepository.DeleteAsync(manager.Id, cancellationToken);
        }

        await UpdateSystemRoleAsync(userId, UserRole.User, cancellationToken);

        var existingCourier = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existingCourier is null)
        {
            return await _courierRepository.AddAsync(new Courier { UserId = userId }, cancellationToken);
        }

        return existingCourier;
    }

    private async Task RemoveStaffProfilesAsync(long userId, CancellationToken cancellationToken)
    {
        var manager = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        if (manager is not null)
        {
            await _managerRepository.DeleteAsync(manager.Id, cancellationToken);
        }

        var courier = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);
        if (courier is not null)
        {
            await _courierRepository.DeleteAsync(courier.Id, cancellationToken);
        }
    }

    private async Task EnsureUserExistsAsync(long userId, CancellationToken cancellationToken)
    {
        _ = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");
    }

    private async Task UpdateSystemRoleAsync(long userId, UserRole role, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");
        user.Role = role;
        await _userRepository.UpdateAsync(user, cancellationToken);
    }

    private static string NormalizeRequired(string value, string errorMessage)
    {
        var normalized = value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ValidationException(errorMessage);
        }

        return normalized;
    }

    private static UserProfileDto Map(User user, Manager? manager, Courier? courier) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Login,
            ResolveActorRole(user, manager, courier),
            user.Role,
            user.Phone,
            manager?.Id,
            manager?.StoreId,
            manager?.HiredAtUtc,
            courier?.Id);

    private static ActorRole ResolveActorRole(User user, Manager? manager, Courier? courier)
    {
        if (user.Role == UserRole.Administrator)
        {
            return ActorRole.Administrator;
        }

        if (manager is not null)
        {
            return ActorRole.Manager;
        }

        if (courier is not null)
        {
            return ActorRole.Courier;
        }

        if (user.Role == UserRole.Guest)
        {
            return ActorRole.Guest;
        }

        return ActorRole.Customer;
    }
}
