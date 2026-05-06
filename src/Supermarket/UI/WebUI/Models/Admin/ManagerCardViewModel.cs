namespace Supermarket.WebUI.Models.Admin;

public sealed class ManagerCardViewModel
{
    public long ManagerId { get; init; }

    public long UserId { get; init; }

    public string Login { get; init; } = string.Empty;

    public long StoreId { get; init; }

    public DateTime HiredAtUtc { get; init; }
}
