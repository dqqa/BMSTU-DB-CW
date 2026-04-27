using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Repositories;

public interface IAddressRepository
{
    Task<Address?> GetByIdAsync(long addressId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Address>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<Address> AddAsync(Address address, CancellationToken cancellationToken = default);

    Task UpdateAsync(Address address, CancellationToken cancellationToken = default);

    Task DeleteAsync(long addressId, CancellationToken cancellationToken = default);
}
