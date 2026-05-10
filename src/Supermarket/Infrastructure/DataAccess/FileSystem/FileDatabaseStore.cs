using System.Text.Json;
using Microsoft.Extensions.Options;
using Supermarket.Infrastructure.Configuration;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal sealed class FileDatabaseStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly SemaphoreSlim _mutex = new(1, 1);
    private readonly AsyncLocal<FileDatabaseSnapshot?> _transactionSnapshot = new();
    private readonly string _dataFilePath;
    private FileDatabaseSnapshot? _snapshot;

    public FileDatabaseStore(IOptions<DataAccessOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var dataPath = options.Value.FileSystem.DataPath;
        _dataFilePath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(dataPath) ? "data/supermarket-data.json" : dataPath,
            AppContext.BaseDirectory);
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        await _mutex.WaitAsync(cancellationToken);

        try
        {
            var snapshot = await GetSnapshotAsync(cancellationToken);
            await PersistSnapshotAsync(snapshot, cancellationToken);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<T> ReadAsync<T>(Func<FileDatabaseSnapshot, T> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_transactionSnapshot.Value is not null)
        {
            return action(_transactionSnapshot.Value);
        }

        await _mutex.WaitAsync(cancellationToken);

        try
        {
            return action(await GetSnapshotAsync(cancellationToken));
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<T> WriteAsync<T>(Func<FileDatabaseSnapshot, T> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_transactionSnapshot.Value is not null)
        {
            return action(_transactionSnapshot.Value);
        }

        await _mutex.WaitAsync(cancellationToken);

        try
        {
            var snapshot = await GetSnapshotAsync(cancellationToken);
            var result = action(snapshot);
            await PersistSnapshotAsync(snapshot, cancellationToken);
            return result;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_transactionSnapshot.Value is not null)
        {
            await action(cancellationToken);
            return;
        }

        await _mutex.WaitAsync(cancellationToken);

        try
        {
            var workingSnapshot = FileRepositoryUtilities.Clone(await GetSnapshotAsync(cancellationToken));
            _transactionSnapshot.Value = workingSnapshot;

            try
            {
                await action(cancellationToken);
                _snapshot = workingSnapshot;
                await PersistSnapshotAsync(_snapshot, cancellationToken);
            }
            finally
            {
                _transactionSnapshot.Value = null;
            }
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_transactionSnapshot.Value is not null)
        {
            return await action(cancellationToken);
        }

        await _mutex.WaitAsync(cancellationToken);

        try
        {
            var workingSnapshot = FileRepositoryUtilities.Clone(await GetSnapshotAsync(cancellationToken));
            _transactionSnapshot.Value = workingSnapshot;

            try
            {
                var result = await action(cancellationToken);
                _snapshot = workingSnapshot;
                await PersistSnapshotAsync(_snapshot, cancellationToken);
                return result;
            }
            finally
            {
                _transactionSnapshot.Value = null;
            }
        }
        finally
        {
            _mutex.Release();
        }
    }

    private async Task<FileDatabaseSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        if (_snapshot is not null)
        {
            return _snapshot;
        }

        if (!File.Exists(_dataFilePath))
        {
            _snapshot = new FileDatabaseSnapshot();
            return _snapshot;
        }

        await using var stream = File.OpenRead(_dataFilePath);
        _snapshot = await JsonSerializer.DeserializeAsync<FileDatabaseSnapshot>(stream, JsonOptions, cancellationToken)
            ?? new FileDatabaseSnapshot();
        return _snapshot;
    }

    private async Task PersistSnapshotAsync(FileDatabaseSnapshot snapshot, CancellationToken cancellationToken)
    {
        var directoryPath = Path.GetDirectoryName(_dataFilePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        var tempPath = $"{_dataFilePath}.tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions, cancellationToken);
        }

        if (File.Exists(_dataFilePath))
        {
            File.Delete(_dataFilePath);
        }

        File.Move(tempPath, _dataFilePath);
    }
}
