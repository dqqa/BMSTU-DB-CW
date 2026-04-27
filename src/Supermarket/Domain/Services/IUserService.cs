using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Services;

public interface IUserService
{
    Task<User> GetUserByIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<User> UpdateUserRoleAsync(long userId, UserRole newRole, CancellationToken cancellationToken = default);
}
