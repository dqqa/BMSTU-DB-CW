using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Models;

public sealed record RegisterUserRequest(
    string FullName,
    string Email,
    string Login,
    string Password);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record UserDto(
    long Id,
    string FullName,
    string Email,
    string Login,
    UserRole Role);
