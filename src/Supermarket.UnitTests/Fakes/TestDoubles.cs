using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;

namespace Supermarket.UnitTests.Fakes;

internal sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; }
}

internal sealed class FakeOrderSettings : IOrderSettings
{
    public TimeSpan PaymentTimeout { get; set; } = TimeSpan.FromMinutes(10);
}

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"HASH::{password}";

    public bool Verify(string password, string passwordHash) => Hash(password) == passwordHash;
}

internal sealed class FakeTransactionManager : ITransactionManager
{
    public Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default) =>
        action(cancellationToken);

    public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default) =>
        action(cancellationToken);
}

internal sealed class InMemoryCacheRepository : ICacheRepository
{
    private readonly Dictionary<string, object?> _storage = [];

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        _storage.TryGetValue(key, out var value);
        return Task.FromResult((T?)value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        _storage[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _storage.Remove(key);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = [];

    public IReadOnlyCollection<User> Users => _users;

    public Task<User?> GetByIdAsync(long userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.SingleOrDefault(x => x.Id == userId));

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Any(x => x.Email == email));

    public Task<bool> LoginExistsAsync(string login, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Any(x => x.Login == login));

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.SingleOrDefault(x => x.Email == email));

    public Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.SingleOrDefault(x => x.Login == login));

    public Task<User> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user.Id == 0)
        {
            user.Id = _users.Count + 1;
        }

        _users.Add(user);
        return Task.FromResult(user);
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        var index = _users.FindIndex(x => x.Id == user.Id);
        _users[index] = user;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryAddressRepository : IAddressRepository
{
    private readonly Dictionary<long, Address> _addresses;

    public InMemoryAddressRepository(IEnumerable<Address> addresses)
    {
        _addresses = addresses.ToDictionary(x => x.Id);
    }

    public Task<Address?> GetByIdAsync(long addressId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_addresses.GetValueOrDefault(addressId));

    public Task<IReadOnlyCollection<Address>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Address>>(_addresses.Values.Where(x => x.UserId == userId).ToArray());

    public Task<Address> AddAsync(Address address, CancellationToken cancellationToken = default)
    {
        if (address.Id == 0)
        {
            address.Id = _addresses.Count + 1;
        }

        _addresses[address.Id] = address;
        return Task.FromResult(address);
    }

    public Task UpdateAsync(Address address, CancellationToken cancellationToken = default)
    {
        _addresses[address.Id] = address;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long addressId, CancellationToken cancellationToken = default)
    {
        _addresses.Remove(addressId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryCartRepository : ICartRepository
{
    private readonly Dictionary<long, Cart> _cartsByUserId;

    public InMemoryCartRepository(IEnumerable<Cart>? carts = null)
    {
        _cartsByUserId = carts?.ToDictionary(x => x.UserId) ?? [];
    }

    public Task<Cart?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_cartsByUserId.GetValueOrDefault(userId));

    public Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        if (cart.Id == 0)
        {
            cart.Id = _cartsByUserId.Count + 1;
        }

        _cartsByUserId[cart.UserId] = cart;
        return Task.FromResult(cart);
    }

    public Task UpdateAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        _cartsByUserId[cart.UserId] = cart;
        return Task.CompletedTask;
    }

    public Task SaveAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        if (cart.Id == 0)
        {
            cart.Id = _cartsByUserId.Count + 1;
        }

        _cartsByUserId[cart.UserId] = cart;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<long, Order> _orders;
    private long _nextId;

    public InMemoryOrderRepository(IEnumerable<Order>? orders = null)
    {
        var initialOrders = orders?.ToArray() ?? [];
        _orders = initialOrders.ToDictionary(x => x.Id);
        _nextId = initialOrders.Length == 0 ? 1 : initialOrders.Max(x => x.Id) + 1;
    }

    public Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        order.Id = _nextId++;
        _orders[order.Id] = order;
        return Task.FromResult(order);
    }

    public Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_orders.GetValueOrDefault(orderId));

    public Task<IReadOnlyCollection<Order>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Order>>(_orders.Values.Where(x => x.UserId == userId).ToArray());

    public Task<IReadOnlyCollection<Order>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Order>>(_orders.Values.Where(x => x.StoreId == storeId).ToArray());

    public Task<IReadOnlyCollection<Order>> GetByDeliveryTypeAndStatusesAsync(
        DeliveryType deliveryType,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Order>>(
            _orders.Values
                .Where(x => x.DeliveryType == deliveryType && statuses.Contains(x.Status))
                .ToArray());

    public Task<IReadOnlyCollection<Order>> GetByCourierIdAndStatusesAsync(
        long courierId,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Order>>(
            _orders.Values
                .Where(x => x.CourierId == courierId && statuses.Contains(x.Status))
                .ToArray());

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryProductRepository : IProductRepository
{
    private readonly Dictionary<long, Product> _products;

    public InMemoryProductRepository(IEnumerable<Product> products)
    {
        _products = products.ToDictionary(x => x.Id);
    }

    public Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_products.GetValueOrDefault(productId));

    public Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Product>>(_products.Values.ToArray());

    public Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Product>>(
            _products.Values.Where(x => x.CategoryId == categoryId).ToArray());

    public Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Product>>(
            productIds
                .Where(_products.ContainsKey)
                .Select(id => _products[id])
                .ToArray());

    public Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        if (product.Id == 0)
        {
            product.Id = _products.Count + 1;
        }

        _products[product.Id] = product;
        return Task.FromResult(product);
    }

    public Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        _products[product.Id] = product;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long productId, CancellationToken cancellationToken = default)
    {
        _products.Remove(productId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryReviewRepository : IReviewRepository
{
    private readonly List<Review> _reviews;

    public InMemoryReviewRepository(IEnumerable<Review>? reviews = null)
    {
        _reviews = reviews?.ToList() ?? [];
    }

    public Task<Review?> GetByIdAsync(long reviewId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_reviews.SingleOrDefault(x => x.Id == reviewId));

    public Task<IReadOnlyCollection<Review>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Review>>(
            _reviews.Where(x => x.ProductId == productId).ToArray());

    public Task<Review?> GetByUserAndProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_reviews.SingleOrDefault(x => x.UserId == userId && x.ProductId == productId));

    public Task<Review> AddAsync(Review review, CancellationToken cancellationToken = default)
    {
        if (review.Id == 0)
        {
            review.Id = _reviews.Count + 1;
        }

        _reviews.Add(review);
        return Task.FromResult(review);
    }

    public Task UpdateAsync(Review review, CancellationToken cancellationToken = default)
    {
        var index = _reviews.FindIndex(x => x.Id == review.Id);
        _reviews[index] = review;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long reviewId, CancellationToken cancellationToken = default)
    {
        _reviews.RemoveAll(x => x.Id == reviewId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryStoreRepository : IStoreRepository
{
    private readonly Dictionary<long, Store> _stores;

    public InMemoryStoreRepository(IEnumerable<Store> stores)
    {
        _stores = stores.ToDictionary(x => x.Id);
    }

    public Task<Store?> GetByIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stores.GetValueOrDefault(storeId));

    public Task<IReadOnlyCollection<Store>> GetStoresAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Store>>(_stores.Values.ToArray());

    public Task<IReadOnlyCollection<Store>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Store>>(_stores.Values.ToArray());

    public Task<Store> AddAsync(Store store, CancellationToken cancellationToken = default)
    {
        if (store.Id == 0)
        {
            store.Id = _stores.Count + 1;
        }

        _stores[store.Id] = store;
        return Task.FromResult(store);
    }

    public Task UpdateAsync(Store store, CancellationToken cancellationToken = default)
    {
        _stores[store.Id] = store;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long storeId, CancellationToken cancellationToken = default)
    {
        _stores.Remove(storeId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryStoreProductRepository : IStoreProductRepository
{
    private readonly List<StoreProduct> _storeProducts;

    public InMemoryStoreProductRepository(IEnumerable<StoreProduct> storeProducts)
    {
        _storeProducts = storeProducts.ToList();
    }

    public Task<StoreProduct?> GetStoreProductAsync(
        long storeId,
        long productId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_storeProducts.SingleOrDefault(x => x.StoreId == storeId && x.ProductId == productId));

    public Task<IReadOnlyCollection<StoreProduct>> GetProductsByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<StoreProduct>>(_storeProducts.Where(x => x.StoreId == storeId).ToArray());

    public Task<IReadOnlyCollection<StoreProduct>> GetStoresByProductAsync(
        long productId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<StoreProduct>>(_storeProducts.Where(x => x.ProductId == productId).ToArray());

    public Task<IReadOnlyCollection<StoreProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<StoreProduct>>(
            _storeProducts.Where(x => productIds.Contains(x.ProductId)).ToArray());

    public Task<StoreProduct> AddAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default)
    {
        _storeProducts.Add(storeProduct);
        return Task.FromResult(storeProduct);
    }

    public Task UpdateAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default)
    {
        var existing = _storeProducts.Single(x => x.StoreId == storeProduct.StoreId && x.ProductId == storeProduct.ProductId);
        existing.Quantity = storeProduct.Quantity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long storeId, long productId, CancellationToken cancellationToken = default)
    {
        _storeProducts.RemoveAll(x => x.StoreId == storeId && x.ProductId == productId);
        return Task.CompletedTask;
    }

    public Task DecreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default)
    {
        foreach (var item in items)
        {
            var storeProduct = _storeProducts.Single(x => x.StoreId == storeId && x.ProductId == item.ProductId);
            storeProduct.Quantity -= item.Quantity;
        }

        return Task.CompletedTask;
    }

    public Task IncreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default)
    {
        foreach (var item in items)
        {
            var storeProduct = _storeProducts.Single(x => x.StoreId == storeId && x.ProductId == item.ProductId);
            storeProduct.Quantity += item.Quantity;
        }

        return Task.CompletedTask;
    }
}

internal sealed class InMemoryCartItemRepository : ICartItemRepository
{
    private readonly List<CartItem> _items;

    public InMemoryCartItemRepository(IEnumerable<CartItem>? items = null)
    {
        _items = items?.ToList() ?? [];
    }

    public Task<CartItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.SingleOrDefault(x => x.Id == itemId));

    public Task<IReadOnlyCollection<CartItem>> GetByCartIdAsync(long cartId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<CartItem>>(_items.Where(x => x.CartId == cartId).ToArray());

    public Task<CartItem> AddAsync(CartItem item, CancellationToken cancellationToken = default)
    {
        if (item.Id == 0)
        {
            item.Id = _items.Count + 1;
        }

        _items.Add(item);
        return Task.FromResult(item);
    }

    public Task UpdateAsync(CartItem item, CancellationToken cancellationToken = default)
    {
        var index = _items.FindIndex(x => x.Id == item.Id);
        _items[index] = item;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long productId, long cartId, CancellationToken cancellationToken = default)
    {
        _items.RemoveAll(x => x.ProductId == productId && x.CartId == cartId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryOrderItemRepository : IOrderItemRepository
{
    private readonly List<OrderItem> _items;

    public InMemoryOrderItemRepository(IEnumerable<OrderItem>? items = null)
    {
        _items = items?.ToList() ?? [];
    }

    public Task<OrderItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.SingleOrDefault(x => x.Id == itemId));

    public Task<IReadOnlyCollection<OrderItem>> GetByOrderIdAsync(long orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<OrderItem>>(_items.Where(x => x.OrderId == orderId).ToArray());

    public Task<IReadOnlyCollection<OrderItem>> GetByOrderIdsAsync(
        IReadOnlyCollection<long> orderIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<OrderItem>>(
            _items.Where(x => orderIds.Contains(x.OrderId)).ToArray());

    public Task<OrderItem> AddAsync(OrderItem item, CancellationToken cancellationToken = default)
    {
        if (item.Id == 0)
        {
            item.Id = _items.Count + 1;
        }

        _items.Add(item);
        return Task.FromResult(item);
    }

    public Task UpdateAsync(OrderItem item, CancellationToken cancellationToken = default)
    {
        var index = _items.FindIndex(x => x.Id == item.Id);
        _items[index] = item;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryCategoryRepository : ICategoryRepository
{
    private readonly Dictionary<long, Category> _categories;

    public InMemoryCategoryRepository(IEnumerable<Category>? categories = null)
    {
        _categories = (categories ?? []).ToDictionary(x => x.Id);
    }

    public Task<Category?> GetByIdAsync(long categoryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_categories.GetValueOrDefault(categoryId));

    public Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Category>>(_categories.Values.ToArray());

    public Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        if (category.Id == 0)
        {
            category.Id = _categories.Count + 1;
        }

        _categories[category.Id] = category;
        return Task.FromResult(category);
    }

    public Task UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        _categories[category.Id] = category;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long categoryId, CancellationToken cancellationToken = default)
    {
        _categories.Remove(categoryId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryPromotionRepository : IPromotionRepository
{
    private readonly Dictionary<long, Promotion> _promotions;
    private readonly Dictionary<long, HashSet<long>> _productIdsByPromotionId;

    public InMemoryPromotionRepository(
        IEnumerable<Promotion>? promotions = null,
        IReadOnlyDictionary<long, IReadOnlyCollection<long>>? productIdsByPromotionId = null)
    {
        _promotions = (promotions ?? []).ToDictionary(x => x.Id);
        _productIdsByPromotionId = productIdsByPromotionId?.ToDictionary(
            x => x.Key,
            x => x.Value.ToHashSet()) ?? [];
    }

    public Task<Promotion?> GetByIdAsync(long promotionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_promotions.GetValueOrDefault(promotionId));

    public Task<IReadOnlyCollection<Promotion>> GetPromotionsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Promotion>>(_promotions.Values.OrderBy(x => x.Id).ToArray());

    public Task<IReadOnlyCollection<Promotion>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Promotion>>(
            _productIdsByPromotionId
                .Where(x => x.Value.Contains(productId) && _promotions.ContainsKey(x.Key))
                .Select(x => _promotions[x.Key])
                .OrderBy(x => x.Id)
                .ToArray());

    public Task<Promotion> AddAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        if (promotion.Id == 0)
        {
            promotion.Id = _promotions.Count == 0 ? 1 : _promotions.Keys.Max() + 1;
        }

        _promotions[promotion.Id] = promotion;
        _productIdsByPromotionId.TryAdd(promotion.Id, []);
        return Task.FromResult(promotion);
    }

    public Task UpdateAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        _promotions[promotion.Id] = promotion;
        _productIdsByPromotionId.TryAdd(promotion.Id, []);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long promotionId, CancellationToken cancellationToken = default)
    {
        _promotions.Remove(promotionId);
        _productIdsByPromotionId.Remove(promotionId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<long>> GetProductIdsAsync(
        long promotionId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<long>>(
            _productIdsByPromotionId.TryGetValue(promotionId, out var productIds)
                ? productIds.OrderBy(x => x).ToArray()
                : Array.Empty<long>());

    public Task ReplaceProductAssignmentsAsync(
        long promotionId,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default)
    {
        _productIdsByPromotionId[promotionId] = productIds.ToHashSet();
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryCourierRepository : ICourierRepository
{
    private readonly Dictionary<long, Courier> _couriers;

    public InMemoryCourierRepository(IEnumerable<Courier>? couriers = null)
    {
        _couriers = (couriers ?? []).ToDictionary(x => x.Id);
    }

    public Task<Courier?> GetByIdAsync(long courierId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_couriers.GetValueOrDefault(courierId));

    public Task<Courier?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_couriers.Values.SingleOrDefault(x => x.UserId == userId));

    public Task<IReadOnlyCollection<Courier>> GetCouriersAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Courier>>(_couriers.Values.ToArray());

    public Task<Courier> AddAsync(Courier courier, CancellationToken cancellationToken = default)
    {
        if (courier.Id == 0)
        {
            courier.Id = _couriers.Count + 1;
        }

        _couriers[courier.Id] = courier;
        return Task.FromResult(courier);
    }

    public Task UpdateAsync(Courier courier, CancellationToken cancellationToken = default)
    {
        _couriers[courier.Id] = courier;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long courierId, CancellationToken cancellationToken = default)
    {
        _couriers.Remove(courierId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryManagerRepository : IManagerRepository
{
    private readonly Dictionary<long, Manager> _managers;

    public InMemoryManagerRepository(IEnumerable<Manager>? managers = null)
    {
        _managers = (managers ?? []).ToDictionary(x => x.Id);
    }

    public Task<Manager?> GetByIdAsync(long managerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_managers.GetValueOrDefault(managerId));

    public Task<Manager?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_managers.Values.SingleOrDefault(x => x.UserId == userId));

    public Task<IReadOnlyCollection<Manager>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<Manager>>(_managers.Values.Where(x => x.StoreId == storeId).ToArray());

    public Task<Manager> AddAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        if (manager.Id == 0)
        {
            manager.Id = _managers.Count + 1;
        }

        _managers[manager.Id] = manager;
        return Task.FromResult(manager);
    }

    public Task UpdateAsync(Manager manager, CancellationToken cancellationToken = default)
    {
        _managers[manager.Id] = manager;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(long managerId, CancellationToken cancellationToken = default)
    {
        _managers.Remove(managerId);
        return Task.CompletedTask;
    }
}
