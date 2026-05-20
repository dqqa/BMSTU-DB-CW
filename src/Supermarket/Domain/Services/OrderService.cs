using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.Domain.Services;

public sealed class OrderService : IOrderService
{
    private readonly IAddressRepository _addressRepository;
    private readonly ICartItemRepository _cartItemRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IClock _clock;
    private readonly IOrderSettings _orderSettings;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IStoreProductRepository _storeProductRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly ITransactionManager _transactionManager;

    public OrderService(
        IAddressRepository addressRepository,
        ICartItemRepository cartItemRepository,
        ICartRepository cartRepository,
        IClock clock,
        IOrderSettings orderSettings,
        IOrderItemRepository orderItemRepository,
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IStoreProductRepository storeProductRepository,
        IStoreRepository storeRepository,
        ITransactionManager transactionManager)
    {
        _addressRepository = addressRepository;
        _cartItemRepository = cartItemRepository;
        _cartRepository = cartRepository;
        _clock = clock;
        _orderSettings = orderSettings;
        _orderItemRepository = orderItemRepository;
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _storeProductRepository = storeProductRepository;
        _storeRepository = storeRepository;
        _transactionManager = transactionManager;
    }

    public async Task<OrderDto> GetOrderByIdAsync(long orderId, CancellationToken cancellationToken = default)
    {
        var order = await LoadOrderAsync(orderId, cancellationToken);
        return Map(order);
    }

    public async Task<IReadOnlyCollection<OrderDto>> GetOrdersByUserAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetByUserIdAsync(userId, cancellationToken);
        return await MapOrdersAsync(orders, cancellationToken);
    }

    public async Task<IReadOnlyCollection<OrderDto>> GetOrdersByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetByStoreIdAsync(storeId, cancellationToken);
        return await MapOrdersAsync(orders, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AvailableStoreDto>> GetAvailableStoresAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var cart = await GetRequiredCartAsync(userId, cancellationToken);
        var products = await GetRequiredProductsAsync(cart.Items, cancellationToken);
        var inventory = await _storeProductRepository.GetByProductIdsAsync(
            cart.Items.Select(x => x.ProductId).Distinct().ToArray(),
            cancellationToken);

        var stores = await _storeRepository.GetAllAsync(cancellationToken);
        var storesById = stores.ToDictionary(x => x.Id);
        var productsById = products.ToDictionary(x => x.Id);

        return inventory
            .GroupBy(x => x.StoreId)
            .Where(group => storesById.ContainsKey(group.Key) && CanFulfill(group, cart.Items))
            .Select(group => new AvailableStoreDto(
                group.Key,
                storesById[group.Key].Address,
                CalculateTotalCost(cart.Items, productsById)))
            .OrderBy(x => x.StoreId)
            .ToArray();
    }

    public Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default) =>
        _transactionManager.ExecuteAsync(async token =>
        {
            var cart = await GetRequiredCartAsync(request.UserId, token);
            var address = await _addressRepository.GetByIdAsync(request.AddressId, token)
                ?? throw new NotFoundException("Адрес доставки не найден.");

            if (address.UserId != request.UserId)
            {
                throw new ValidationException("Адрес не принадлежит пользователю.");
            }

            var store = await _storeRepository.GetByIdAsync(request.StoreId, token)
                ?? throw new NotFoundException("Магазин не найден.");

            var products = await GetRequiredProductsAsync(cart.Items, token);
            var inventory = await _storeProductRepository.GetByProductIdsAsync(
                cart.Items.Select(x => x.ProductId).Distinct().ToArray(),
                token);

            var selectedStoreInventory = inventory.Where(x => x.StoreId == store.Id).ToArray();
            if (!CanFulfill(selectedStoreInventory, cart.Items))
            {
                throw new ValidationException("Выбранный магазин не может собрать заказ в полном объеме.");
            }

            var productsById = products.ToDictionary(x => x.Id);
            var createdAtUtc = _clock.UtcNow;

            var order = new Order
            {
                UserId = request.UserId,
                StoreId = request.StoreId,
                AddressId = request.AddressId,
                DeliveryType = request.DeliveryType,
                Status = OrderStatus.Pending,
                CreatedAtUtc = createdAtUtc,
                PayBeforeUtc = createdAtUtc.Add(_orderSettings.PaymentTimeout),
                DeliverAtUtc = request.DeliverAtUtc,
                Items = cart.Items.Select(item =>
                {
                    var product = productsById[item.ProductId];

                    return new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price,
                        Discount = product.Discount
                    };
                }).ToList()
            };

            var savedOrder = await _orderRepository.AddAsync(order, token);
            savedOrder.Items = await PersistOrderItemsAsync(
                savedOrder.Id,
                order.Items,
                token);

            await _storeProductRepository.DecreaseQuantitiesAsync(
                savedOrder.StoreId,
                ToProductQuantities(savedOrder.Items),
                token);

            cart.Clear();
            await _cartRepository.SaveAsync(cart, token);

            return Map(savedOrder);
        }, cancellationToken);

    public Task<OrderDto> ConfirmOrderAsync(long userId, long orderId, CancellationToken cancellationToken = default) =>
        _transactionManager.ExecuteAsync(async token =>
        {
            var order = await LoadOrderAsync(orderId, token);

            if (order.UserId != userId)
            {
                throw new ValidationException("Заказ не принадлежит пользователю.");
            }

            if (order.Status != OrderStatus.Pending)
            {
                throw new ValidationException("Подтверждать можно только заказ в статусе «Ожидает подтверждения».");
            }

            if (_clock.UtcNow > order.PayBeforeUtc)
            {
                order.Status = OrderStatus.Cancelled;
                await _orderRepository.UpdateAsync(order, token);

                var cart = await _cartRepository.GetByUserIdAsync(userId, token) ??
                    new Cart
                    {
                        UserId = userId,
                        CreatedAtUtc = _clock.UtcNow
                    };

                cart.MergeItems(order.Items.Select(x => new CartItem
                {
                    ProductId = x.ProductId,
                    Quantity = x.Quantity
                }));

                await _cartRepository.SaveAsync(cart, token);
                await _storeProductRepository.IncreaseQuantitiesAsync(
                    order.StoreId,
                    ToProductQuantities(order.Items),
                    token);

                throw new OrderExpiredException(order.Id, order.PayBeforeUtc);
            }

            order.Status = OrderStatus.Confirmed;
            await _orderRepository.UpdateAsync(order, token);

            return Map(order);
        }, cancellationToken);

    public async Task UpdateOrderStatusAsync(
        long orderId,
        OrderStatus status,
        CancellationToken cancellationToken = default)
    {
        var order = await LoadOrderAsync(orderId, cancellationToken);
        if (!CanTransition(order.Status, status))
        {
            throw new ValidationException($"Нельзя перевести заказ из статуса {order.Status} в {status}.");
        }

        order.Status = status;
        await _orderRepository.UpdateAsync(order, cancellationToken);
    }

    private async Task<Cart> GetRequiredCartAsync(long userId, CancellationToken cancellationToken)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new ValidationException("Корзина пользователя не найдена.");

        cart.Items = (await _cartItemRepository.GetByCartIdAsync(cart.Id, cancellationToken)).ToList();

        if (cart.Items.Count == 0)
        {
            throw new ValidationException("Нельзя оформить заказ с пустой корзиной.");
        }

        if (cart.Items.Any(x => x.Quantity <= 0))
        {
            throw new ValidationException("Количество товара в корзине должно быть больше нуля.");
        }

        return cart;
    }

    private async Task<IReadOnlyCollection<Product>> GetRequiredProductsAsync(
        IReadOnlyCollection<CartItem> items,
        CancellationToken cancellationToken)
    {
        var productIds = items.Select(x => x.ProductId).Distinct().ToArray();
        var products = await _productRepository.GetByIdsAsync(productIds, cancellationToken);
        var productsById = products.ToDictionary(x => x.Id);

        foreach (var productId in productIds)
        {
            if (!productsById.ContainsKey(productId))
            {
                throw new NotFoundException($"Товар {productId} не найден.");
            }
        }

        return products;
    }

    private async Task<Order> LoadOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        return order;
    }

    private async Task<IReadOnlyCollection<OrderDto>> MapOrdersAsync(
        IReadOnlyCollection<Order> orders,
        CancellationToken cancellationToken)
    {
        var result = new List<OrderDto>(orders.Count);

        foreach (var order in orders.OrderByDescending(x => x.CreatedAtUtc))
        {
            order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
            result.Add(Map(order));
        }

        return result;
    }

    private async Task<List<OrderItem>> PersistOrderItemsAsync(
        long orderId,
        IReadOnlyCollection<OrderItem> items,
        CancellationToken cancellationToken)
    {
        var persistedItems = new List<OrderItem>(items.Count);

        foreach (var item in items)
        {
            item.OrderId = orderId;
            persistedItems.Add(await _orderItemRepository.AddAsync(item, cancellationToken));
        }

        return persistedItems;
    }

    private static IReadOnlyCollection<ProductQuantityRequest> ToProductQuantities(IEnumerable<OrderItem> items) =>
        items.Select(x => new ProductQuantityRequest(x.ProductId, x.Quantity)).ToArray();

    private static bool CanFulfill(IEnumerable<StoreProduct> inventory, IReadOnlyCollection<CartItem> cartItems)
    {
        var inventoryByProductId = inventory.ToDictionary(x => x.ProductId, x => x.Quantity);

        return cartItems.All(item =>
            inventoryByProductId.TryGetValue(item.ProductId, out var quantity) &&
            quantity >= item.Quantity);
    }

    private static decimal CalculateTotalCost(
        IEnumerable<CartItem> cartItems,
        IReadOnlyDictionary<long, Product> productsById) =>
        cartItems.Sum(item => productsById[item.ProductId].EffectivePrice * (decimal)item.Quantity);

    private static bool CanTransition(OrderStatus currentStatus, OrderStatus nextStatus) =>
        currentStatus switch
        {
            OrderStatus.Pending => nextStatus is OrderStatus.Confirmed or OrderStatus.Cancelled,
            OrderStatus.Confirmed => nextStatus is OrderStatus.Preparing or OrderStatus.Cancelled,
            OrderStatus.Preparing => nextStatus is OrderStatus.OutForDelivery or OrderStatus.Delivered or OrderStatus.Cancelled,
            OrderStatus.OutForDelivery => nextStatus == OrderStatus.Delivered,
            _ => false
        };

    private static OrderDto Map(Order order) =>
        new(
            order.Id,
            order.UserId,
            order.StoreId,
            order.AddressId,
            order.DeliveryType,
            order.Status,
            order.CreatedAtUtc,
            order.PayBeforeUtc,
            order.Items.Sum(x => x.TotalPrice),
            order.Items
                .Select(x => new OrderItemDto(
                    x.ProductId,
                    x.ProductName,
                    x.Quantity,
                    x.UnitPrice,
                    x.Discount,
                    x.TotalPrice))
                .ToArray());
}
