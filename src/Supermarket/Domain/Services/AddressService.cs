using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class AddressService : IAddressService
{
    private readonly IAddressRepository _addressRepository;
    private readonly IUserRepository _userRepository;

    public AddressService(IAddressRepository addressRepository, IUserRepository userRepository)
    {
        _addressRepository = addressRepository;
        _userRepository = userRepository;
    }

    public async Task<Address> GetAddressByIdAsync(long addressId, CancellationToken cancellationToken = default) =>
        await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException("Адрес не найден.");

    public async Task<IReadOnlyCollection<Address>> GetAddressesByUserIdAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        _ = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

        return await _addressRepository.GetByUserIdAsync(userId, cancellationToken);
    }

    public async Task<Address> CreateAddressAsync(Address address, CancellationToken cancellationToken = default)
    {
        await EnsureUserExistsAsync(address.UserId, cancellationToken);
        ValidateAddress(address);
        return await _addressRepository.AddAsync(address, cancellationToken);
    }

    public async Task<Address> UpdateAddressAsync(
        long userId,
        Address address,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetAddressByIdAsync(address.Id, cancellationToken);
        if (existing.UserId != userId)
        {
            throw new ValidationException("Адрес не принадлежит пользователю.");
        }

        address.UserId = userId;
        ValidateAddress(address);
        await _addressRepository.UpdateAsync(address, cancellationToken);
        return address;
    }

    public async Task DeleteAddressAsync(long userId, long addressId, CancellationToken cancellationToken = default)
    {
        var existing = await GetAddressByIdAsync(addressId, cancellationToken);
        if (existing.UserId != userId)
        {
            throw new ValidationException("Адрес не принадлежит пользователю.");
        }

        await _addressRepository.DeleteAsync(addressId, cancellationToken);
    }

    private async Task EnsureUserExistsAsync(long userId, CancellationToken cancellationToken)
    {
        _ = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");
    }

    private static void ValidateAddress(Address address)
    {
        if (string.IsNullOrWhiteSpace(address.City) ||
            string.IsNullOrWhiteSpace(address.Street) ||
            string.IsNullOrWhiteSpace(address.House) ||
            string.IsNullOrWhiteSpace(address.PostalCode))
        {
            throw new ValidationException("Адрес должен содержать город, улицу, дом и почтовый индекс.");
        }
    }
}
