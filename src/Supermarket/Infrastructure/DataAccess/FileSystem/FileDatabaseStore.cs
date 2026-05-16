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
        NormalizeSnapshot(_snapshot);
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

    private static void NormalizeSnapshot(FileDatabaseSnapshot snapshot)
    {
        snapshot.Users ??= [];
        snapshot.Addresses ??= [];
        snapshot.Categories ??= [];
        snapshot.Stores ??= [];
        snapshot.Products ??= [];
        snapshot.Promotions ??= [];
        snapshot.ProductPromotions ??= [];
        snapshot.StoreProducts ??= [];
        snapshot.Carts ??= [];
        snapshot.CartItems ??= [];
        snapshot.Orders ??= [];
        snapshot.OrderItems ??= [];
        snapshot.Reviews ??= [];
        snapshot.Couriers ??= [];
        snapshot.Managers ??= [];

        snapshot.NextUserId = NormalizeNextId(snapshot.NextUserId, snapshot.Users.Select(x => x.Id));
        snapshot.NextAddressId = NormalizeNextId(snapshot.NextAddressId, snapshot.Addresses.Select(x => x.Id));
        snapshot.NextCategoryId = NormalizeNextId(snapshot.NextCategoryId, snapshot.Categories.Select(x => x.Id));
        snapshot.NextStoreId = NormalizeNextId(snapshot.NextStoreId, snapshot.Stores.Select(x => x.Id));
        snapshot.NextProductId = NormalizeNextId(snapshot.NextProductId, snapshot.Products.Select(x => x.Id));
        snapshot.NextPromotionId = NormalizeNextId(snapshot.NextPromotionId, snapshot.Promotions.Select(x => x.Id));
        snapshot.NextCartId = NormalizeNextId(snapshot.NextCartId, snapshot.Carts.Select(x => x.Id));
        snapshot.NextCartItemId = NormalizeNextId(snapshot.NextCartItemId, snapshot.CartItems.Select(x => x.Id));
        snapshot.NextOrderId = NormalizeNextId(snapshot.NextOrderId, snapshot.Orders.Select(x => x.Id));
        snapshot.NextOrderItemId = NormalizeNextId(snapshot.NextOrderItemId, snapshot.OrderItems.Select(x => x.Id));
        snapshot.NextReviewId = NormalizeNextId(snapshot.NextReviewId, snapshot.Reviews.Select(x => x.Id));
        snapshot.NextCourierId = NormalizeNextId(snapshot.NextCourierId, snapshot.Couriers.Select(x => x.Id));
        snapshot.NextManagerId = NormalizeNextId(snapshot.NextManagerId, snapshot.Managers.Select(x => x.Id));
    }

    private static long NormalizeNextId(long currentNextId, IEnumerable<long> existingIds)
    {
        var normalizedCurrent = currentNextId <= 0 ? 1 : currentNextId;
        var maxExistingId = existingIds.DefaultIfEmpty(0).Max();
        var minSafeNextId = maxExistingId + 1;
        return Math.Max(normalizedCurrent, minSafeNextId);
    }
}
