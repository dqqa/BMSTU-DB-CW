namespace Supermarket.Infrastructure.Configuration;

public sealed class OrderSettingsOptions
{
    public const string SectionName = "BusinessLogic:Orders";

    public int PaymentTimeoutMinutes { get; set; } = 10;
}
