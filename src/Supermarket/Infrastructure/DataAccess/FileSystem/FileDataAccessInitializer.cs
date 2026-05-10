using Supermarket.Infrastructure.DataAccess.Services;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal sealed class FileDataAccessInitializer : IDataAccessInitializer
{
    private readonly FileDatabaseStore _store;

    public FileDataAccessInitializer(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _store.EnsureCreatedAsync(cancellationToken);
}
