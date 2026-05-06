namespace Supermarket.WebUI.Models.Orders;

public sealed class CreateOrderPageViewModel
{
    public bool HasCartItems { get; init; }

    public string? StoreAvailabilityMessage { get; init; }

    public CreateOrderFormViewModel Form { get; init; } = new();

    public IReadOnlyCollection<AddressOptionViewModel> Addresses { get; init; } = Array.Empty<AddressOptionViewModel>();

    public IReadOnlyCollection<AvailableStoreViewModel> Stores { get; init; } = Array.Empty<AvailableStoreViewModel>();
}
