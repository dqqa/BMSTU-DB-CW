using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class CourierRepository : ICourierRepository
{
    private readonly SupermarketDbContext _dbContext;

    public CourierRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Courier?> GetByIdAsync(long courierId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(courierId, nameof(courierId));

        var entity = await _dbContext.Couriers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == courierId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<Courier?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));

        var entity = await _dbContext.Couriers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Courier>> GetCouriersAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Couriers
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);

    public async Task<Courier> AddAsync(Courier courier, CancellationToken cancellationToken = default)
    {
        ValidateEntity(courier, nameof(courier));

        var entity = courier.ToEntity();
        await _dbContext.Couriers.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Courier courier, CancellationToken cancellationToken = default)
    {
        ValidateEntity(courier, nameof(courier));
        ValidatePositiveId(courier.Id, nameof(courier.Id));

        var entity = await _dbContext.Couriers.SingleOrDefaultAsync(x => x.Id == courier.Id, cancellationToken)
            ?? throw new NotFoundException("Курьер не найден.");

        entity.UserId = courier.UserId;
        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long courierId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(courierId, nameof(courierId));

        var entity = await _dbContext.Couriers.SingleOrDefaultAsync(x => x.Id == courierId, cancellationToken)
            ?? throw new NotFoundException("Курьер не найден.");

        _dbContext.Couriers.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
