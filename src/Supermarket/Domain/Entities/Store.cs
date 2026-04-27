namespace Supermarket.Domain.Entities;

public sealed class Store
{
    public long Id { get; set; }

    public string Address { get; set; } = string.Empty;

    public decimal Area { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
}
