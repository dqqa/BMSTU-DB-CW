using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class ManagerRepository : IManagerRepository
{
    private readonly SupermarketDbContext _dbContext;

    public ManagerRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Manager?> GetByIdAsync(long managerId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(managerId, nameof(managerId));

        var entity = await _dbContext.Managers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == managerId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<Manager?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));

        var entity = await _dbContext.Managers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Manager>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(storeId, nameof(storeId));

        return await _dbContext.Managers
            .AsNoTracking()
            .Where(x => x.StoreId == storeId)
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Manager> AddAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        ValidateEntity(manager, nameof(manager));

        var entity = manager.ToEntity();
        await _dbContext.Managers.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        ValidateEntity(manager, nameof(manager));
        ValidatePositiveId(manager.Id, nameof(manager.Id));

        var entity = await _dbContext.Managers.SingleOrDefaultAsync(x => x.Id == manager.Id, cancellationToken)
            ?? throw new NotFoundException("Менеджер не найден.");

        entity.UserId = manager.UserId;
        entity.StoreId = manager.StoreId;
        entity.HiredAtUtc = manager.HiredAtUtc;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long managerId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(managerId, nameof(managerId));

        var entity = await _dbContext.Managers.SingleOrDefaultAsync(x => x.Id == managerId, cancellationToken)
            ?? throw new NotFoundException("Менеджер не найден.");

        _dbContext.Managers.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
