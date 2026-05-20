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

    [Fact]
    public async Task GetAvailableDeliveryOrdersAsync_ReturnsOnlyCourierOrdersWithAllowedStatuses()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }],
            [
                new Order { Id = 1, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.Confirmed, DeliveryType = DeliveryType.Courier, CreatedAtUtc = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc) },
                new Order { Id = 2, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.Preparing, DeliveryType = DeliveryType.Courier, CreatedAtUtc = new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc) },
                new Order { Id = 3, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.OutForDelivery, DeliveryType = DeliveryType.Courier, CreatedAtUtc = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc) },
                new Order { Id = 4, UserId = 10, StoreId = 1, AddressId = 1, Status = OrderStatus.Confirmed, DeliveryType = DeliveryType.Pickup, CreatedAtUtc = new DateTime(2026, 1, 1, 13, 0, 0, DateTimeKind.Utc) }
            ],
            [
                new OrderItem { Id = 1, OrderId = 1, ProductId = 100, ProductName = "Milk", Quantity = 1, UnitPrice = 100m, Discount = 0m },
                new OrderItem { Id = 2, OrderId = 2, ProductId = 101, ProductName = "Bread", Quantity = 2, UnitPrice = 50m, Discount = 0m },
                new OrderItem { Id = 3, OrderId = 3, ProductId = 102, ProductName = "Tea", Quantity = 1, UnitPrice = 200m, Discount = 0m }
            ],
            [new Store { Id = 1, Address = "Store" }],
            [new Address { Id = 1, UserId = 10, City = "Moscow", Street = "Lenina", House = "1", PostalCode = "101000" }]);

        var result = await service.GetAvailableDeliveryOrdersAsync();

        Assert.Equal([2L, 1L], result.Select(x => x.OrderId));
        Assert.Equal(100m, result.Last().TotalCost);
        Assert.Equal(100m, result.First().TotalCost);
    }

    [Fact]
    public async Task GetActiveDeliveryOrdersAsync_ReturnsOnlyCourierActiveOrders()
    {
        var service = CreateService(
            [new Courier { Id = 1, UserId = 7 }, new Courier { Id = 2, UserId = 8 }],
            [
                new Order { Id = 1, UserId = 10, StoreId = 1, AddressId = 1, CourierId = 1, Status = OrderStatus.OutForDelivery, DeliveryType = DeliveryType.Courier, CreatedAtUtc = new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc) },
                new Order { Id = 2, UserId = 10, StoreId = 1, AddressId = 1, CourierId = 2, Status = OrderStatus.OutForDelivery, DeliveryType = DeliveryType.Courier, CreatedAtUtc = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc) },
                new Order { Id = 3, UserId = 10, StoreId = 1, AddressId = 1, CourierId = 1, Status = OrderStatus.Delivered, DeliveryType = DeliveryType.Courier, CreatedAtUtc = new DateTime(2026, 1, 1, 13, 0, 0, DateTimeKind.Utc) }
            ],
            [new OrderItem { Id = 1, OrderId = 1, ProductId = 100, ProductName = "Milk", Quantity = 1, UnitPrice = 150m, Discount = 0m }],
            [new Store { Id = 1, Address = "Store" }],
            [new Address { Id = 1, UserId = 10, City = "Moscow", Street = "Lenina", House = "1", PostalCode = "101000" }]);

        var result = await service.GetActiveDeliveryOrdersAsync(1);

        var order = Assert.Single(result);
        Assert.Equal(1, order.OrderId);
        Assert.Equal(150m, order.TotalCost);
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
