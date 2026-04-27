using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;
using Supermarket.Infrastructure.DataAccess.Mappers;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.Repositories;

public sealed class AddressRepository : IAddressRepository
{
    private readonly SupermarketDbContext _dbContext;

    public AddressRepository(SupermarketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Address?> GetByIdAsync(long addressId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(addressId, nameof(addressId));

        var entity = await _dbContext.Addresses
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == addressId, cancellationToken);

        return entity?.ToDomain();
    }

    public async Task<IReadOnlyCollection<Address>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(userId, nameof(userId));

        return await _dbContext.Addresses
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Id)
            .Select(x => x.ToDomain())
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Address> AddAsync(Address address, CancellationToken cancellationToken = default)
    {
        ValidateEntity(address, nameof(address));

        var entity = address.ToEntity();
        await _dbContext.Addresses.AddAsync(entity, cancellationToken);
        await SaveChangesAsync(_dbContext, cancellationToken);
        return entity.ToDomain();
    }

    public async Task UpdateAsync(Address address, CancellationToken cancellationToken = default)
    {
        ValidateEntity(address, nameof(address));
        ValidatePositiveId(address.Id, nameof(address.Id));

        var entity = await _dbContext.Addresses.SingleOrDefaultAsync(x => x.Id == address.Id, cancellationToken)
            ?? throw new NotFoundException("Адрес не найден.");

        entity.UserId = address.UserId;
        entity.City = address.City;
        entity.Street = address.Street;
        entity.House = address.House;
        entity.Apartment = address.Apartment;
        entity.PostalCode = address.PostalCode;

        await SaveChangesAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(long addressId, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(addressId, nameof(addressId));

        var entity = await _dbContext.Addresses.SingleOrDefaultAsync(x => x.Id == addressId, cancellationToken)
            ?? throw new NotFoundException("Адрес не найден.");

        _dbContext.Addresses.Remove(entity);
        await SaveChangesAsync(_dbContext, cancellationToken);
    }
}
