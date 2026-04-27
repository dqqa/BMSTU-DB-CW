using Supermarket.Domain.Enums;

namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class UserEntity
{
    public long Id { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Login { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public string? Phone { get; set; }

    public List<AddressEntity> Addresses { get; set; } = [];

    public CartEntity? Cart { get; set; }

    public List<OrderEntity> Orders { get; set; } = [];

    public List<ReviewEntity> Reviews { get; set; } = [];
}
