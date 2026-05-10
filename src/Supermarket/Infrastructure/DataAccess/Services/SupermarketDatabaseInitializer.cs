namespace Supermarket.Infrastructure.DataAccess.Services;

public sealed class SupermarketDatabaseInitializer
{
    private readonly IDataAccessInitializer _initializer;

    public SupermarketDatabaseInitializer(IDataAccessInitializer initializer)
    {
        _initializer = initializer;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _initializer.InitializeAsync(cancellationToken);
}
