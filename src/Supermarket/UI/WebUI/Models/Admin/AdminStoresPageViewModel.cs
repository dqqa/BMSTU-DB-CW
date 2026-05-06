namespace Supermarket.WebUI.Models.Admin;

public sealed class AdminStoresPageViewModel
{
    public IReadOnlyCollection<StoreCardViewModel> Items { get; init; } = Array.Empty<StoreCardViewModel>();

    public StoreEditViewModel EditForm { get; init; } = new();
}
