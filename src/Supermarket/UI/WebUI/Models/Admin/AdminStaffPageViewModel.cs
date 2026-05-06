namespace Supermarket.WebUI.Models.Admin;

public sealed class AdminStaffPageViewModel
{
    public AdminCreateUserViewModel CreateUserForm { get; init; } = new();

    public string? SearchLogin { get; init; }

    public UserProfileCardViewModel? FoundUser { get; init; }

    public IReadOnlyCollection<StoreCardViewModel> Stores { get; init; } = Array.Empty<StoreCardViewModel>();

    public long? SelectedManagersStoreId { get; init; }

    public IReadOnlyCollection<ManagerCardViewModel> Managers { get; init; } = Array.Empty<ManagerCardViewModel>();

    public IReadOnlyCollection<CourierCardViewModel> Couriers { get; init; } = Array.Empty<CourierCardViewModel>();
}
