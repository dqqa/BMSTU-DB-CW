using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<User> GetUserByIdAsync(long userId, CancellationToken cancellationToken = default) =>
        await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

    public async Task<User> UpdateUserRoleAsync(long userId, UserRole newRole, CancellationToken cancellationToken = default)
    {
        var user = await GetUserByIdAsync(userId, cancellationToken);
        user.Role = newRole;
        await _userRepository.UpdateAsync(user, cancellationToken);
        return user;
    }
}
