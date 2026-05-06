namespace Supermarket.WebUI.Models.Admin;

public sealed class UserProfileCardViewModel
{
    public long UserId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Login { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string? Phone { get; init; }

    public long? ManagerStoreId { get; init; }

    public string? ManagerStoreAddress { get; init; }

    public long? CourierId { get; init; }
}
