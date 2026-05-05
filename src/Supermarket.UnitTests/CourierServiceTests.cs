using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class CourierServiceTests
{
    [Fact]
    public async Task GetCourierByIdAsync_ReturnsCourier()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }],
            [],
            []);

        var result = await service.GetCourierByIdAsync(1);

        Assert.Equal(7, result.UserId);
    }

    [Fact]
    public async Task GetAvailableCouriersAsync_ReturnsAllCouriers()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }],
            [],
            []);

        var result = await service.GetAvailableCouriersAsync(1);

        Assert.Single(result);
    }

    [Fact]
    public async Task AssignCourierToOrderAsync_AssignsCourierAndChangesStatus()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }],
            [new Order { Id = 5, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.Preparing, DeliveryType = DeliveryType.Courier }],
            []);

        var result = await service.AssignCourierToOrderAsync(1, 5);

        Assert.Equal(1, result.CourierId);
        Assert.Equal(OrderStatus.OutForDelivery, result.Status);
    }

    [Fact]
    public async Task AssignCourierToOrderAsync_ThrowsForPickupOrder()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }],
            [new Order { Id = 5, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.Preparing, DeliveryType = DeliveryType.Pickup }],
            []);

        var action = () => service.AssignCourierToOrderAsync(1, 5);

        await Assert.ThrowsAsync<ValidationException>(action);
    }

    [Fact]
    public async Task UpdateDeliveryStatusAsync_ChangesStatusToDelivered()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }],
            [new Order { Id = 5, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.OutForDelivery, DeliveryType = DeliveryType.Courier }],
            [],
            [new Store { Id = 1, Address = "Store" }],
            [new Address { Id = 1, UserId = 10, City = "Moscow", Street = "Lenina", House = "1", PostalCode = "101000" }]);

        var result = await service.UpdateDeliveryStatusAsync(5, OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Delivered, result.Status);
    }

    [Fact]
    public async Task CompleteOwnDeliveryAsync_ThrowsWhenCourierAssignedToDifferentOrder()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }, new Courier { Id = 2, UserId = 8 }],
            [new Order
            {
                Id = 5,
                UserId = 10,
                StoreId = 1,
                AddressId = 1,
                CourierId = 2,
                Status = OrderStatus.OutForDelivery,
                DeliveryType = DeliveryType.Courier
            }],
            [],
            [new Store { Id = 1, Address = "Store" }],
            [new Address { Id = 1, UserId = 10, City = "Moscow", Street = "Lenina", House = "1", PostalCode = "101000" }]);

        var action = () => service.CompleteOwnDeliveryAsync(1, 5);

        await Assert.ThrowsAsync<ValidationException>(action);
    }

    private static CourierService CreateService(
        IEnumerable<Courier> couriers,
        IEnumerable<Order> orders,
        IEnumerable<OrderItem> items,
        IEnumerable<Store>? stores = null,
        IEnumerable<Address>? addresses = null) =>
        new(
            new InMemoryAddressRepository(addresses ?? []),
            new InMemoryCourierRepository(couriers),
            new InMemoryOrderItemRepository(items),
            new InMemoryOrderRepository(orders),
            new InMemoryStoreRepository(stores ?? []));
}
