using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Supermarket.Infrastructure.Logging;

public static class FileLoggingExtensions
{
    public static ILoggingBuilder AddSupermarketFileLogging(
        this ILoggingBuilder builder,
        IConfigurationSection configurationSection)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configurationSection);

        var options = new FileLoggingOptions
        {
            Path = configurationSection["Path"] ?? "logs/supermarket.log"
        };
        builder.AddProvider(new FileLoggerProvider(options));
        return builder;
    }
}
