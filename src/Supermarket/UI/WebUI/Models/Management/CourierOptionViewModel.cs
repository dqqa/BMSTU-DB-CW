namespace Supermarket.WebUI.Models.Management;

public sealed class CourierOptionViewModel
{
    public long CourierId { get; init; }

    public long UserId { get; init; }

    public string Login { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;
}
