using Supermarket.Domain.Entities;
using Supermarket.Domain.Models;

namespace Supermarket.Domain.Services;

public interface IStaffService
{
    Task<UserActorState> GetUserActorStateByIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<UserProfileDto> GetUserProfileByLoginAsync(string login, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Manager>> GetManagersByStoreAsync(long storeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Courier>> GetCouriersAsync(CancellationToken cancellationToken = default);

    Task SetGuestRoleAsync(long userId, CancellationToken cancellationToken = default);

    Task SetCustomerRoleAsync(long userId, CancellationToken cancellationToken = default);

    Task SetAdministratorRoleAsync(long userId, CancellationToken cancellationToken = default);

    Task<Manager> SetManagerRoleAsync(long userId, long storeId, CancellationToken cancellationToken = default);

    Task<Courier> SetCourierRoleAsync(long userId, CancellationToken cancellationToken = default);
}
