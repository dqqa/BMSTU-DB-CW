using Microsoft.EntityFrameworkCore;

namespace Supermarket.Infrastructure.DataAccess.Services;

internal sealed class EfDataAccessInitializer : IDataAccessInitializer
{
    private readonly SupermarketDbContext _dbContext;

    public EfDataAccessInitializer(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Database.EnsureCreatedAsync(cancellationToken);
}
