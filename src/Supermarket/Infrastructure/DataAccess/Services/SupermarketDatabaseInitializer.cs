using Microsoft.EntityFrameworkCore;

namespace Supermarket.Infrastructure.DataAccess.Services;

public sealed class SupermarketDatabaseInitializer
{
    private readonly SupermarketDbContext _dbContext;

    public SupermarketDatabaseInitializer(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Database.EnsureCreatedAsync(cancellationToken);
}
