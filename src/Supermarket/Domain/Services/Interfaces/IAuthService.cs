using Supermarket.Domain.Models;

namespace Supermarket.Domain.Services;

public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default);

    Task<UserDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
