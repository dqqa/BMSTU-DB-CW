namespace Supermarket.Infrastructure.Logging;

public sealed class FileLoggingOptions
{
    public const string SectionName = "FileLogging";

    public string Path { get; set; } = "logs/supermarket.log";
}
