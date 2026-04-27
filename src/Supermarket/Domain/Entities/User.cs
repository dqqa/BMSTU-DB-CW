using Supermarket.Domain.Enums;

namespace Supermarket.Domain.Entities;

public sealed class User
{
    public long Id { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Login { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    public string? Phone { get; set; }
}
