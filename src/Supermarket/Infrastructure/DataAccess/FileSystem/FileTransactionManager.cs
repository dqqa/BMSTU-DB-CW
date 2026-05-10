using Supermarket.Domain.Abstractions;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal sealed class FileTransactionManager : ITransactionManager
{
    private readonly FileDatabaseStore _store;

    public FileTransactionManager(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default) =>
        _store.ExecuteInTransactionAsync(action, cancellationToken);

    public Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default) =>
        _store.ExecuteInTransactionAsync(action, cancellationToken);
}
