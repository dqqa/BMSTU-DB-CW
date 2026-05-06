namespace Supermarket.WebUI.Models.Profile;

public sealed class ProfilePageViewModel
{
    public long UserId { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Login { get; init; } = string.Empty;

    public string? Phone { get; init; }

    public string Role { get; init; } = string.Empty;

    public UpdateContactInfoViewModel Contact { get; init; } = new();

    public ChangePasswordViewModel Password { get; init; } = new();
}
