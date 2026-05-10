namespace Supermarket.Infrastructure.Configuration;

public sealed class DataAccessOptions
{
    public const string SectionName = "DataAccess";

    public string Provider { get; set; } = "Postgres";

    public FileSystemDataAccessOptions FileSystem { get; set; } = new();
}

public sealed class FileSystemDataAccessOptions
{
    public string DataPath { get; set; } = "data/supermarket-data.json";
}
