using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.UnitTests.Fakes;

namespace Supermarket.UnitTests;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task GetAvailableStoresAsync_ReturnsOnlyStoresThatCanFulfillEntireCart()
    {
        var service = CreateOrderService(
            new Cart
            {
                Id = 1,
                UserId = 7,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                Items =
                [
                    new CartItem { ProductId = 1, Quantity = 2 },
                    new CartItem { ProductId = 2, Quantity = 1 }
                ]
            },
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 10m },
                new Product { Id = 2, Name = "Хлеб", Price = 50m, Discount = 0m }
            ],
            [
                new Store { Id = 1, Address = "Store 1" },
                new Store { Id = 2, Address = "Store 2" }
            ],
            [
                new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 5 },
                new StoreProduct { StoreId = 1, ProductId = 2, Quantity = 2 },
                new StoreProduct { StoreId = 2, ProductId = 1, Quantity = 1 },
                new StoreProduct { StoreId = 2, ProductId = 2, Quantity = 10 }
            ]);

        var stores = await service.GetAvailableStoresAsync(7);

        var store = Assert.Single(stores);
        Assert.Equal(1, store.StoreId);
        Assert.Equal(230m, store.EstimatedTotalCost);
    }

    [Fact]
    public async Task CreateOrderAsync_CreatesPendingOrder_ClearsCart_AndDecreasesInventory()
    {
        var cart = new Cart
        {
            Id = 1,
            UserId = 7,
            CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
            Items = [new CartItem { ProductId = 1, Quantity = 2 }]
        };

        var storeProducts = new[]
        {
            new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 5 }
        };

        var cartRepository = new InMemoryCartRepository([cart]);
        var inventoryRepository = new InMemoryStoreProductRepository(storeProducts);

        var service = CreateOrderService(
            cartRepository,
            inventoryRepository,
            products:
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 10m }
            ],
            stores:
            [
                new Store { Id = 1, Address = "Store 1" }
            ],
            addresses:
            [
                new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }
            ],
            cartItems:
            [
                new CartItem { CartId = 1, ProductId = 1, Quantity = 2 }
            ]);

        var order = await service.CreateOrderAsync(new CreateOrderRequest(7, 1, 10, DeliveryType.Courier));

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(new DateTime(2026, 4, 27, 10, 10, 0, DateTimeKind.Utc), order.PayBeforeUtc);
        Assert.Equal(180m, order.TotalCost);
        Assert.Empty((await cartRepository.GetByUserIdAsync(7))!.Items);
        Assert.Equal(3, storeProducts.Single().Quantity);
    }

    [Fact]
    public async Task CreateOrderAsync_ThrowsValidation_WhenStoreCannotFulfillOrder()
    {
        var service = CreateOrderService(
            new Cart
            {
                Id = 1,
                UserId = 7,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                Items = [new CartItem { ProductId = 1, Quantity = 2 }]
            },
            [
                new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }
            ],
            [
                new Store { Id = 1, Address = "Store 1" }
            ],
            [
                new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 1 }
            ],
            [
                new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }
            ]);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateOrderAsync(
            new CreateOrderRequest(7, 1, 10, DeliveryType.Courier)));
    }

    [Fact]
    public async Task ConfirmOrderAsync_ConfirmsPendingOrder_WhenPaymentWindowIsActive()
    {
        var clock = new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 5, 0, DateTimeKind.Utc) };
        var orderRepository = new InMemoryOrderRepository(
        [
            new Order
            {
                Id = 15,
                UserId = 7,
                StoreId = 1,
                AddressId = 10,
                Status = OrderStatus.Pending,
                DeliveryType = DeliveryType.Courier,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                PayBeforeUtc = new DateTime(2026, 4, 27, 10, 10, 0, DateTimeKind.Utc)
            }
        ]);
        var orderItemRepository = new InMemoryOrderItemRepository(
        [
            new OrderItem { OrderId = 15, ProductId = 1, ProductName = "Молоко", Quantity = 1, UnitPrice = 100m, Discount = 0m }
        ]);

        var service = CreateOrderService(
            new InMemoryCartRepository(),
            new InMemoryStoreProductRepository([new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 5 }]),
            new InMemoryProductRepository([new Product { Id = 1, Name = "Молоко", Price = 100m }]),
            new InMemoryStoreRepository([new Store { Id = 1, Address = "Store 1" }]),
            new InMemoryAddressRepository([new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }]),
            orderItemRepository,
            orderRepository,
            clock);

        var result = await service.ConfirmOrderAsync(7, 15);

        Assert.Equal(OrderStatus.Confirmed, result.Status);
    }

    [Fact]
    public async Task ConfirmOrderAsync_CancelsExpiredOrder_AndRestoresCartAndInventory()
    {
        var clock = new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 11, 0, DateTimeKind.Utc) };
        var cartRepository = new InMemoryCartRepository();
        var inventory = new[]
        {
            new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 3 }
        };

        var orderRepository = new InMemoryOrderRepository(
        [
            new Order
            {
                Id = 15,
                UserId = 7,
                StoreId = 1,
                AddressId = 10,
                Status = OrderStatus.Pending,
                DeliveryType = DeliveryType.Courier,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                PayBeforeUtc = new DateTime(2026, 4, 27, 10, 10, 0, DateTimeKind.Utc)
            }
        ]);
        var orderItemRepository = new InMemoryOrderItemRepository(
        [
            new OrderItem { OrderId = 15, ProductId = 1, ProductName = "Молоко", Quantity = 2, UnitPrice = 100m, Discount = 0m }
        ]);

        var service = CreateOrderService(
            cartRepository,
            new InMemoryStoreProductRepository(inventory),
            new InMemoryProductRepository([new Product { Id = 1, Name = "Молоко", Price = 100m }]),
            new InMemoryStoreRepository([new Store { Id = 1, Address = "Store 1" }]),
            new InMemoryAddressRepository([new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }]),
            orderItemRepository,
            orderRepository,
            clock);

        await Assert.ThrowsAsync<OrderExpiredException>(() => service.ConfirmOrderAsync(7, 15));

        Assert.Equal(OrderStatus.Cancelled, (await orderRepository.GetByIdAsync(15))!.Status);
        Assert.Equal(2, (await cartRepository.GetByUserIdAsync(7))!.Items.Single().Quantity);
        Assert.Equal(5, inventory.Single().Quantity);
    }

    [Fact]
    public async Task GetOrderByIdAsync_ReturnsOrderWithPersistedItems()
    {
        var orderRepository = new InMemoryOrderRepository(
        [
            new Order
            {
                Id = 21,
                UserId = 7,
                StoreId = 1,
                AddressId = 10,
                Status = OrderStatus.Confirmed,
                DeliveryType = DeliveryType.Pickup,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                PayBeforeUtc = new DateTime(2026, 4, 27, 10, 10, 0, DateTimeKind.Utc)
            }
        ]);
        var orderItemRepository = new InMemoryOrderItemRepository(
        [
            new OrderItem { OrderId = 21, ProductId = 1, ProductName = "Молоко", Quantity = 1, UnitPrice = 100m, Discount = 0m }
        ]);

        var service = CreateOrderService(
            new InMemoryCartRepository(),
            new InMemoryStoreProductRepository([]),
            new InMemoryProductRepository([]),
            new InMemoryStoreRepository([new Store { Id = 1, Address = "Store 1" }]),
            new InMemoryAddressRepository([new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }]),
            orderItemRepository,
            orderRepository,
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });

        var result = await service.GetOrderByIdAsync(21);

        Assert.Single(result.Items);
        Assert.Equal(100m, result.TotalCost);
    }

    [Fact]
    public async Task CreateOrderAsync_UsesConfiguredPaymentTimeout()
    {
        var clock = new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) };
        var settings = new FakeOrderSettings { PaymentTimeout = TimeSpan.FromMinutes(25) };

        var service = CreateOrderService(
            new InMemoryCartRepository(
            [
                new Cart
                {
                    Id = 1,
                    UserId = 7,
                    CreatedAtUtc = clock.UtcNow,
                    Items = [new CartItem { ProductId = 1, Quantity = 1 }]
                }
            ]),
            new InMemoryCartItemRepository(
            [
                new CartItem { CartId = 1, ProductId = 1, Quantity = 1 }
            ]),
            new InMemoryStoreProductRepository([new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 5 }]),
            new InMemoryProductRepository([new Product { Id = 1, Name = "Молоко", Price = 100m }]),
            new InMemoryStoreRepository([new Store { Id = 1, Address = "Store 1" }]),
            new InMemoryAddressRepository([new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }]),
            new InMemoryOrderItemRepository(),
            new InMemoryOrderRepository(),
            clock,
            settings);

        var order = await service.CreateOrderAsync(new CreateOrderRequest(7, 1, 10, DeliveryType.Courier));

        Assert.Equal(clock.UtcNow.AddMinutes(25), order.PayBeforeUtc);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_ChangesStatus_WhenTransitionIsValid()
    {
        var orderRepository = new InMemoryOrderRepository(
        [
            new Order
            {
                Id = 22,
                UserId = 7,
                StoreId = 1,
                AddressId = 10,
                Status = OrderStatus.Confirmed,
                DeliveryType = DeliveryType.Pickup,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                PayBeforeUtc = new DateTime(2026, 4, 27, 10, 10, 0, DateTimeKind.Utc)
            }
        ]);
        var service = CreateOrderService(
            new InMemoryCartRepository(),
            new InMemoryStoreProductRepository([]),
            new InMemoryProductRepository([]),
            new InMemoryStoreRepository([]),
            new InMemoryAddressRepository([]),
            new InMemoryOrderItemRepository([]),
            orderRepository,
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });

        await service.UpdateOrderStatusAsync(22, OrderStatus.Preparing);

        Assert.Equal(OrderStatus.Preparing, (await orderRepository.GetByIdAsync(22))!.Status);
    }

    [Fact]
    public async Task GetOrdersByUserAsync_ReturnsOnlyOrdersOfRequestedUser()
    {
        var service = CreateOrderService(
            new InMemoryCartRepository(),
            new InMemoryStoreProductRepository([]),
            new InMemoryProductRepository([]),
            new InMemoryStoreRepository([]),
            new InMemoryAddressRepository([]),
            new InMemoryOrderItemRepository(
            [
                new OrderItem { OrderId = 1, ProductId = 1, ProductName = "Молоко", Quantity = 1, UnitPrice = 100m, Discount = 0m }
            ]),
            new InMemoryOrderRepository(
            [
                new Order { Id = 1, UserId = 7, StoreId = 1, AddressId = 10, Status = OrderStatus.Pending, DeliveryType = DeliveryType.Courier, CreatedAtUtc = DateTime.UtcNow, PayBeforeUtc = DateTime.UtcNow.AddMinutes(10) },
                new Order { Id = 2, UserId = 8, StoreId = 1, AddressId = 11, Status = OrderStatus.Pending, DeliveryType = DeliveryType.Courier, CreatedAtUtc = DateTime.UtcNow, PayBeforeUtc = DateTime.UtcNow.AddMinutes(10) }
            ]),
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });

        var result = await service.GetOrdersByUserAsync(7);

        var order = Assert.Single(result);
        Assert.Equal(1, order.OrderId);
    }

    [Fact]
    public async Task GetOrdersByStoreAsync_ReturnsOnlyOrdersOfRequestedStore()
    {
        var service = CreateOrderService(
            new InMemoryCartRepository(),
            new InMemoryStoreProductRepository([]),
            new InMemoryProductRepository([]),
            new InMemoryStoreRepository([]),
            new InMemoryAddressRepository([]),
            new InMemoryOrderItemRepository(
            [
                new OrderItem { OrderId = 1, ProductId = 1, ProductName = "Молоко", Quantity = 1, UnitPrice = 100m, Discount = 0m }
            ]),
            new InMemoryOrderRepository(
            [
                new Order { Id = 1, UserId = 7, StoreId = 1, AddressId = 10, Status = OrderStatus.Pending, DeliveryType = DeliveryType.Courier, CreatedAtUtc = DateTime.UtcNow, PayBeforeUtc = DateTime.UtcNow.AddMinutes(10) },
                new Order { Id = 2, UserId = 8, StoreId = 2, AddressId = 11, Status = OrderStatus.Pending, DeliveryType = DeliveryType.Courier, CreatedAtUtc = DateTime.UtcNow, PayBeforeUtc = DateTime.UtcNow.AddMinutes(10) }
            ]),
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });

        var result = await service.GetOrdersByStoreAsync(1);

        var order = Assert.Single(result);
        Assert.Equal(1, order.StoreId);
    }

    [Fact]
    public async Task CreateOrderAsync_UsesCartItemsRepository_WhenCartAggregateItemsAreStale()
    {
        var cartRepository = new InMemoryCartRepository(
        [
            new Cart
            {
                Id = 1,
                UserId = 7,
                CreatedAtUtc = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc),
                Items = []
            }
        ]);

        var service = CreateOrderService(
            cartRepository,
            new InMemoryCartItemRepository(
            [
                new CartItem { CartId = 1, ProductId = 1, Quantity = 2 }
            ]),
            new InMemoryStoreProductRepository([new StoreProduct { StoreId = 1, ProductId = 1, Quantity = 5 }]),
            new InMemoryProductRepository([new Product { Id = 1, Name = "Молоко", Price = 100m, Discount = 0m }]),
            new InMemoryStoreRepository([new Store { Id = 1, Address = "Store 1" }]),
            new InMemoryAddressRepository([new Address { Id = 10, UserId = 7, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }]),
            new InMemoryOrderItemRepository(),
            new InMemoryOrderRepository(),
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });

        var order = await service.CreateOrderAsync(new CreateOrderRequest(7, 1, 10, DeliveryType.Courier));

        Assert.Equal(200m, order.TotalCost);
    }

    private static OrderService CreateOrderService(
        Cart cart,
        IEnumerable<Product> products,
        IEnumerable<Store> stores,
        IEnumerable<StoreProduct> storeProducts,
        IEnumerable<Address>? addresses = null)
    {
        var cartItems = cart.Items
            .Select(item => new CartItem
            {
                CartId = cart.Id,
                ProductId = item.ProductId,
                Quantity = item.Quantity
            })
            .ToArray();

        return CreateOrderService(
            new InMemoryCartRepository([cart]),
            new InMemoryCartItemRepository(cartItems),
            new InMemoryStoreProductRepository(storeProducts),
            new InMemoryProductRepository(products),
            new InMemoryStoreRepository(stores),
            new InMemoryAddressRepository(addresses ?? [new Address { Id = 1, UserId = cart.UserId, City = "Москва", Street = "Ленина", House = "1", PostalCode = "101000" }]),
            new InMemoryOrderItemRepository(),
            new InMemoryOrderRepository(),
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });
    }

    private static OrderService CreateOrderService(
        InMemoryCartRepository cartRepository,
        InMemoryStoreProductRepository inventoryRepository,
        IEnumerable<Product> products,
        IEnumerable<Store> stores,
        IEnumerable<Address> addresses,
        IEnumerable<CartItem>? cartItems = null)
    {
        return CreateOrderService(
            cartRepository,
            new InMemoryCartItemRepository(cartItems),
            inventoryRepository,
            new InMemoryProductRepository(products),
            new InMemoryStoreRepository(stores),
            new InMemoryAddressRepository(addresses),
            new InMemoryOrderItemRepository(),
            new InMemoryOrderRepository(),
            new FakeClock { UtcNow = new DateTime(2026, 4, 27, 10, 0, 0, DateTimeKind.Utc) });
    }

    private static OrderService CreateOrderService(
        InMemoryCartRepository cartRepository,
        InMemoryStoreProductRepository inventoryRepository,
        InMemoryProductRepository productRepository,
        InMemoryStoreRepository storeRepository,
        InMemoryAddressRepository addressRepository,
        InMemoryOrderItemRepository orderItemRepository,
        InMemoryOrderRepository orderRepository,
        FakeClock clock,
        FakeOrderSettings? orderSettings = null)
    {
        return CreateOrderService(
            cartRepository,
            new InMemoryCartItemRepository(),
            inventoryRepository,
            productRepository,
            storeRepository,
            addressRepository,
            orderItemRepository,
            orderRepository,
            clock,
            orderSettings);
    }

    private static OrderService CreateOrderService(
        InMemoryCartRepository cartRepository,
        InMemoryCartItemRepository cartItemRepository,
        InMemoryStoreProductRepository inventoryRepository,
        InMemoryProductRepository productRepository,
        InMemoryStoreRepository storeRepository,
        InMemoryAddressRepository addressRepository,
        InMemoryOrderItemRepository orderItemRepository,
        InMemoryOrderRepository orderRepository,
        FakeClock clock,
        FakeOrderSettings? orderSettings = null)
    {
        return new OrderService(
            addressRepository,
            cartItemRepository,
            cartRepository,
            clock,
            orderSettings ?? new FakeOrderSettings(),
            orderItemRepository,
            orderRepository,
            productRepository,
            inventoryRepository,
            storeRepository,
            new FakeTransactionManager());
    }
}
