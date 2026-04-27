namespace Supermarket.Infrastructure.DataAccess.Entities;

public sealed class AddressEntity
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string City { get; set; } = string.Empty;

    public string Street { get; set; } = string.Empty;

    public string House { get; set; } = string.Empty;

    public string? Apartment { get; set; }

    public string PostalCode { get; set; } = string.Empty;

    public UserEntity? User { get; set; }

    public List<OrderEntity> Orders { get; set; } = [];
}
