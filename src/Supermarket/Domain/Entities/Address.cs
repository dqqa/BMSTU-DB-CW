namespace Supermarket.Domain.Entities;

public sealed class Address
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string City { get; set; } = string.Empty;

    public string Street { get; set; } = string.Empty;

    public string House { get; set; } = string.Empty;

    public string? Apartment { get; set; }

    public string PostalCode { get; set; } = string.Empty;

    public string DisplayText =>
        string.IsNullOrWhiteSpace(Apartment)
            ? $"{City}, {Street}, {House}, {PostalCode}"
            : $"{City}, {Street}, {House}, кв. {Apartment}, {PostalCode}";
}
