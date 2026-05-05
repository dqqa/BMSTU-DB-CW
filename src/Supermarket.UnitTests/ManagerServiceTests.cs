using Supermarket.Domain.Entities;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class ManagerServiceTests
{
    [Fact]
    public async Task GetManagerByIdAsync_ReturnsManager()
    {
        var service = CreateService(
            [new User { Id = 7, FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" }],
            [new Store { Id = 1, Address = "Store 1", Area = 100m }],
            [new Manager { Id = 1, UserId = 7, StoreId = 1, HiredAtUtc = DateTime.UtcNow }]);

        var result = await service.GetManagerByIdAsync(1);

        Assert.Equal(7, result.UserId);
    }

    [Fact]
    public async Task GetManagersByStoreAsync_ReturnsStoreManagers()
    {
        var service = CreateService(
            [new User { Id = 7, FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" }],
            [new Store { Id = 1, Address = "Store 1", Area = 100m }],
            [new Manager { Id = 1, UserId = 7, StoreId = 1, HiredAtUtc = DateTime.UtcNow }]);

        var result = await service.GetManagersByStoreAsync(1);

        Assert.Single(result);
    }

    [Fact]
    public async Task CreateManagerAsync_AddsManager()
    {
        var service = CreateService(
            [new User { Id = 7, FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" }],
            [new Store { Id = 1, Address = "Store 1", Area = 100m }],
            []);

        var result = await service.CreateManagerAsync(new Manager { UserId = 7, StoreId = 1 });

        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task UpdateManagerAsync_UpdatesManager()
    {
        var service = CreateService(
            [new User { Id = 7, FullName = "Иван", Email = "ivan@mail.ru", Login = "ivan", PasswordHash = "hash" }],
            [new Store { Id = 1, Address = "Store 1", Area = 100m }],
            [new Manager { Id = 1, UserId = 7, StoreId = 1, HiredAtUtc = DateTime.UtcNow }]);

        var result = await service.UpdateManagerAsync(new Manager { Id = 1, UserId = 7, StoreId = 1, HiredAtUtc = DateTime.UtcNow.AddDays(1) });

        Assert.Equal(1, result.Id);
    }

    private static ManagerService CreateService(
        IEnumerable<User> users,
        IEnumerable<Store> stores,
        IEnumerable<Manager> managers) =>
        new(
            new InMemoryAddressRepository([]),
            new InMemoryCourierRepository([]),
            new InMemoryManagerRepository(managers),
            new InMemoryOrderItemRepository([]),
            new InMemoryOrderRepository([]),
            new InMemoryStoreRepository(stores),
            CreateUsers(users));

    private static InMemoryUserRepository CreateUsers(IEnumerable<User> users)
    {
        var repository = new InMemoryUserRepository();
        foreach (var user in users)
        {
            repository.AddAsync(user).GetAwaiter().GetResult();
        }

        return repository;
    }
}
