using Supermarket.Domain.Entities;

namespace Supermarket.Domain.Services;

public interface IAddressService
{
    Task<Address> GetAddressByIdAsync(long addressId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Address>> GetAddressesByUserIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<Address> CreateAddressAsync(Address address, CancellationToken cancellationToken = default);

    Task<Address> UpdateAddressAsync(long userId, Address address, CancellationToken cancellationToken = default);

    Task DeleteAddressAsync(long userId, long addressId, CancellationToken cancellationToken = default);
}
