using Supermarket.Domain.Abstractions;
using Supermarket.Infrastructure.Configuration;

namespace Supermarket.Infrastructure.Services;

public sealed class ConfiguredOrderSettings : IOrderSettings
{
    public ConfiguredOrderSettings(OrderSettingsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.PaymentTimeoutMinutes <= 0)
        {
            throw new InvalidOperationException("BusinessLogic:Orders:PaymentTimeoutMinutes must be greater than zero.");
        }

        PaymentTimeout = TimeSpan.FromMinutes(options.PaymentTimeoutMinutes);
    }

    public TimeSpan PaymentTimeout { get; }
}
