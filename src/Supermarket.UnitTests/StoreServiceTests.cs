using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class StoreServiceTests
{
    [Fact]
    public async Task GetStoreByIdAsync_ReturnsStore()
    {
        var service = new StoreService(new InMemoryStoreRepository([new Store { Id = 1, Address = "Store 1", Area = 100m }]));

        var result = await service.GetStoreByIdAsync(1);

        Assert.Equal("Store 1", result.Address);
    }

    [Fact]
    public async Task GetStoresAsync_ReturnsRequestedPage()
    {
        var service = new StoreService(new InMemoryStoreRepository(
        [
            new Store { Id = 1, Address = "Store 1", Area = 100m },
            new Store { Id = 2, Address = "Store 2", Area = 120m }
        ]));

        var result = await service.GetStoresAsync(2, 1);

        var store = Assert.Single(result);
        Assert.Equal(2, store.Id);
    }

    [Fact]
    public async Task CreateStoreAsync_AddsStore()
    {
        var repository = new InMemoryStoreRepository([]);
        var service = new StoreService(repository);

        var result = await service.CreateStoreAsync(new Store { Address = "Store 1", Area = 100m });

        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task UpdateStoreAsync_UpdatesExistingStore()
    {
        var repository = new InMemoryStoreRepository([new Store { Id = 1, Address = "Old", Area = 100m }]);
        var service = new StoreService(repository);

        var result = await service.UpdateStoreAsync(new Store { Id = 1, Address = "New", Area = 150m });

        Assert.Equal("New", result.Address);
    }

    [Fact]
    public async Task DeleteStoreAsync_RemovesStore()
    {
        var repository = new InMemoryStoreRepository([new Store { Id = 1, Address = "Old", Area = 100m }]);
        var service = new StoreService(repository);

        await service.DeleteStoreAsync(1);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetStoreByIdAsync(1));
    }
}
