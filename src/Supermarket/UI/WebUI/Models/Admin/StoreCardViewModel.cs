namespace Supermarket.WebUI.Models.Admin;

public sealed class StoreCardViewModel
{
    public long StoreId { get; init; }

    public string Address { get; init; } = string.Empty;

    public decimal Area { get; init; }

    public string PhoneNumber { get; init; } = string.Empty;
}
