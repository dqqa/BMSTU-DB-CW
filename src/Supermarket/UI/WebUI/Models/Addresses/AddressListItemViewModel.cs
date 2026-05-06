namespace Supermarket.WebUI.Models.Addresses;

public sealed class AddressListItemViewModel
{
    public long Id { get; init; }

    public string DisplayText { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string Street { get; init; } = string.Empty;

    public string House { get; init; } = string.Empty;

    public string? Apartment { get; init; }

    public string PostalCode { get; init; } = string.Empty;
}
