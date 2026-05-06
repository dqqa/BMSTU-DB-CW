namespace Supermarket.WebUI.Models.Addresses;

public sealed class AddressListViewModel
{
    public IReadOnlyCollection<AddressListItemViewModel> Items { get; init; } = Array.Empty<AddressListItemViewModel>();
}
