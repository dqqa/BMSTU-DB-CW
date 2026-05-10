namespace Supermarket.Infrastructure.DataAccess.Services;

public interface IDataAccessInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
