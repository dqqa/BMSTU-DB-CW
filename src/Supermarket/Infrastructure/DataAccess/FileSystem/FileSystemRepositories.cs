using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;
using static Supermarket.Infrastructure.DataAccess.FileSystem.FileRepositoryUtilities;
using static Supermarket.Infrastructure.DataAccess.FileSystem.FileSnapshotValidation;
using static Supermarket.Infrastructure.DataAccess.Repositories.RepositoryUtilities;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal sealed class FileUserRepository : IUserRepository
{
    private readonly FileDatabaseStore _store;

    public FileUserRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<User?> GetByIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => Clone(snapshot.Users.SingleOrDefault(x => x.Id == userId)),
            cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => snapshot.Users.Any(x => x.Email == email), cancellationToken);

    public Task<bool> LoginExistsAsync(string login, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => snapshot.Users.Any(x => x.Login == login), cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => Clone(snapshot.Users.SingleOrDefault(x => x.Email == email)),
            cancellationToken);

    public Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => Clone(snapshot.Users.SingleOrDefault(x => x.Login == login)),
            cancellationToken);

    public Task<User> AddAsync(User user, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(user, nameof(user));
            EnsureUniqueUser(snapshot, user);

            var stored = Clone(user);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextUserId++;
            }

            snapshot.Users.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(user, nameof(user));
            ValidatePositiveId(user.Id, nameof(user.Id));
            EnsureUniqueUser(snapshot, user);

            var index = snapshot.Users.FindIndex(x => x.Id == user.Id);
            if (index < 0)
            {
                throw new NotFoundException("Пользователь не найден.");
            }

            snapshot.Users[index] = Clone(user);
            return null;
        }, cancellationToken);

    private static void EnsureUniqueUser(FileDatabaseSnapshot snapshot, User user)
    {
        if (snapshot.Users.Any(x => x.Id != user.Id && x.Email == user.Email))
        {
            ThrowUniqueConstraint();
        }

        if (snapshot.Users.Any(x => x.Id != user.Id && x.Login == user.Login))
        {
            ThrowUniqueConstraint();
        }
    }
}

internal sealed class FileAddressRepository : IAddressRepository
{
    private readonly FileDatabaseStore _store;

    public FileAddressRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Address?> GetByIdAsync(long addressId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Addresses.SingleOrDefault(x => x.Id == addressId)), cancellationToken);

    public Task<IReadOnlyCollection<Address>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.Addresses.Where(x => x.UserId == userId).OrderBy(x => x.Id)),
            cancellationToken);

    public Task<Address> AddAsync(Address address, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(address, nameof(address));
            EnsureUserExists(snapshot, address.UserId);

            var stored = Clone(address);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextAddressId++;
            }

            snapshot.Addresses.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Address address, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(address, nameof(address));
            ValidatePositiveId(address.Id, nameof(address.Id));
            EnsureUserExists(snapshot, address.UserId);

            var index = snapshot.Addresses.FindIndex(x => x.Id == address.Id);
            if (index < 0)
            {
                throw new NotFoundException("Адрес не найден.");
            }

            snapshot.Addresses[index] = Clone(address);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long addressId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            if (snapshot.Orders.Any(x => x.AddressId == addressId))
            {
                ThrowForeignKeyConstraint();
            }

            snapshot.Addresses.RemoveAll(x => x.Id == addressId);
            return null;
        }, cancellationToken);
}

internal sealed class FileCategoryRepository : ICategoryRepository
{
    private readonly FileDatabaseStore _store;

    public FileCategoryRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Category?> GetByIdAsync(long categoryId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Categories.SingleOrDefault(x => x.Id == categoryId)), cancellationToken);

    public Task<IReadOnlyCollection<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => CloneCollection(snapshot.Categories.OrderBy(x => x.Id)), cancellationToken);

    public Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(category, nameof(category));
            EnsureUniqueCategory(snapshot, category);

            var stored = Clone(category);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextCategoryId++;
            }

            snapshot.Categories.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Category category, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(category, nameof(category));
            ValidatePositiveId(category.Id, nameof(category.Id));
            EnsureUniqueCategory(snapshot, category);

            var index = snapshot.Categories.FindIndex(x => x.Id == category.Id);
            if (index < 0)
            {
                throw new NotFoundException("Категория не найдена.");
            }

            snapshot.Categories[index] = Clone(category);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long categoryId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            if (snapshot.Products.Any(x => x.CategoryId == categoryId))
            {
                ThrowForeignKeyConstraint();
            }

            snapshot.Categories.RemoveAll(x => x.Id == categoryId);
            return null;
        }, cancellationToken);

    private static void EnsureUniqueCategory(FileDatabaseSnapshot snapshot, Category category)
    {
        if (snapshot.Categories.Any(x => x.Id != category.Id && x.Name == category.Name))
        {
            ThrowUniqueConstraint();
        }
    }
}

internal sealed class FileStoreRepository : IStoreRepository
{
    private readonly FileDatabaseStore _store;

    public FileStoreRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Store?> GetByIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Stores.SingleOrDefault(x => x.Id == storeId)), cancellationToken);

    public Task<IReadOnlyCollection<Store>> GetStoresAsync(CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => CloneCollection(snapshot.Stores.OrderBy(x => x.Id)), cancellationToken);

    public Task<IReadOnlyCollection<Store>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => CloneCollection(snapshot.Stores.OrderBy(x => x.Id)), cancellationToken);

    public Task<Store> AddAsync(Store store, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(store, nameof(store));

            var stored = Clone(store);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextStoreId++;
            }

            snapshot.Stores.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Store store, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(store, nameof(store));
            ValidatePositiveId(store.Id, nameof(store.Id));

            var index = snapshot.Stores.FindIndex(x => x.Id == store.Id);
            if (index < 0)
            {
                throw new NotFoundException("Магазин не найден.");
            }

            snapshot.Stores[index] = Clone(store);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long storeId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            if (snapshot.Orders.Any(x => x.StoreId == storeId) || snapshot.Managers.Any(x => x.StoreId == storeId))
            {
                ThrowForeignKeyConstraint();
            }

            snapshot.StoreProducts.RemoveAll(x => x.StoreId == storeId);
            snapshot.Stores.RemoveAll(x => x.Id == storeId);
            return null;
        }, cancellationToken);
}

internal sealed class FileProductRepository : IProductRepository
{
    private readonly FileDatabaseStore _store;

    public FileProductRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot =>
            {
                var product = snapshot.Products.SingleOrDefault(x => x.Id == productId);
                return product is null ? null : FilePromotionProjection.MapProduct(snapshot, product);
            },
            cancellationToken);

    public Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => FilePromotionProjection.MapProducts(snapshot, snapshot.Products.OrderBy(x => x.Id)),
            cancellationToken);

    public Task<IReadOnlyCollection<Product>> GetProductsByCategoryAsync(
        long categoryId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => FilePromotionProjection.MapProducts(
                snapshot,
                snapshot.Products.Where(x => x.CategoryId == categoryId).OrderBy(x => x.Id)),
            cancellationToken);

    public Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => FilePromotionProjection.MapProducts(
                snapshot,
                snapshot.Products.Where(x => productIds.Contains(x.Id)).OrderBy(x => x.Id)),
            cancellationToken);

    public Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(product, nameof(product));
            EnsureCategory(snapshot, product.CategoryId);

            var stored = Clone(product);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextProductId++;
            }

            snapshot.Products.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Product product, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(product, nameof(product));
            ValidatePositiveId(product.Id, nameof(product.Id));
            EnsureCategory(snapshot, product.CategoryId);

            var index = snapshot.Products.FindIndex(x => x.Id == product.Id);
            if (index < 0)
            {
                throw new NotFoundException("Товар не найден.");
            }

            snapshot.Products[index] = Clone(product);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long productId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            if (snapshot.OrderItems.Any(x => x.ProductId == productId) || snapshot.CartItems.Any(x => x.ProductId == productId))
            {
                ThrowForeignKeyConstraint();
            }

            snapshot.StoreProducts.RemoveAll(x => x.ProductId == productId);
            snapshot.Reviews.RemoveAll(x => x.ProductId == productId);
            snapshot.Products.RemoveAll(x => x.Id == productId);
            return null;
        }, cancellationToken);
}

internal sealed class FileStoreProductRepository : IStoreProductRepository
{
    private readonly FileDatabaseStore _store;

    public FileStoreProductRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<StoreProduct?> GetStoreProductAsync(
        long storeId,
        long productId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => Clone(snapshot.StoreProducts.SingleOrDefault(x => x.StoreId == storeId && x.ProductId == productId)),
            cancellationToken);

    public Task<IReadOnlyCollection<StoreProduct>> GetProductsByStoreAsync(
        long storeId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.StoreProducts.Where(x => x.StoreId == storeId).OrderBy(x => x.ProductId)),
            cancellationToken);

    public Task<IReadOnlyCollection<StoreProduct>> GetStoresByProductAsync(
        long productId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.StoreProducts.Where(x => x.ProductId == productId).OrderBy(x => x.StoreId)),
            cancellationToken);

    public Task<IReadOnlyCollection<StoreProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.StoreProducts.Where(x => productIds.Contains(x.ProductId))),
            cancellationToken);

    public Task<StoreProduct> AddAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(storeProduct, nameof(storeProduct));
            EnsureStore(snapshot, storeProduct.StoreId);
            EnsureProduct(snapshot, storeProduct.ProductId);

            if (snapshot.StoreProducts.Any(x => x.StoreId == storeProduct.StoreId && x.ProductId == storeProduct.ProductId))
            {
                ThrowUniqueConstraint();
            }

            var stored = Clone(storeProduct);
            snapshot.StoreProducts.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(StoreProduct storeProduct, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(storeProduct, nameof(storeProduct));
            EnsureStore(snapshot, storeProduct.StoreId);
            EnsureProduct(snapshot, storeProduct.ProductId);

            var existing = snapshot.StoreProducts.SingleOrDefault(x => x.StoreId == storeProduct.StoreId && x.ProductId == storeProduct.ProductId);
            if (existing is null)
            {
                throw new NotFoundException("Остаток магазина не найден.");
            }

            existing.Quantity = storeProduct.Quantity;
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long storeId, long productId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            snapshot.StoreProducts.RemoveAll(x => x.StoreId == storeId && x.ProductId == productId);
            return null;
        }, cancellationToken);

    public Task DecreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            foreach (var item in items)
            {
                var storeProduct = snapshot.StoreProducts.SingleOrDefault(x => x.StoreId == storeId && x.ProductId == item.ProductId)
                    ?? throw new NotFoundException("Остаток магазина не найден.");
                if (storeProduct.Quantity < item.Quantity)
                {
                    throw new ValidationException("Недостаточно товара на остатке магазина.");
                }

                storeProduct.Quantity -= item.Quantity;
            }

            return null;
        }, cancellationToken);

    public Task IncreaseQuantitiesAsync(
        long storeId,
        IReadOnlyCollection<ProductQuantityRequest> items,
        CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            foreach (var item in items)
            {
                var storeProduct = snapshot.StoreProducts.SingleOrDefault(x => x.StoreId == storeId && x.ProductId == item.ProductId)
                    ?? throw new NotFoundException("Остаток магазина не найден.");
                storeProduct.Quantity += item.Quantity;
            }

            return null;
        }, cancellationToken);
}

internal sealed class FileCartRepository : ICartRepository
{
    private readonly FileDatabaseStore _store;

    public FileCartRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Cart?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Carts.SingleOrDefault(x => x.UserId == userId)), cancellationToken);

    public async Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        await SaveAsync(cart, cancellationToken);
        return await GetByUserIdAsync(cart.UserId, cancellationToken)
            ?? throw new NotFoundException("Корзина не найдена после сохранения.");
    }

    public Task UpdateAsync(Cart cart, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(cart, nameof(cart));
            EnsureUserExists(snapshot, cart.UserId);

            var existingIndex = snapshot.Carts.FindIndex(x => x.UserId == cart.UserId);
            var stored = Clone(cart);
            if (existingIndex < 0)
            {
                if (stored.Id == 0)
                {
                    stored.Id = snapshot.NextCartId++;
                }

                snapshot.Carts.Add(stored);
            }
            else
            {
                if (snapshot.Carts.Any(x => x.Id != stored.Id && x.UserId == stored.UserId))
                {
                    ThrowUniqueConstraint();
                }

                snapshot.Carts[existingIndex] = stored;
            }

            return null;
        }, cancellationToken);

    public Task SaveAsync(Cart cart, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(cart, nameof(cart));
            EnsureUserExists(snapshot, cart.UserId);

            var stored = Clone(cart);
            var existingIndex = snapshot.Carts.FindIndex(x => x.UserId == stored.UserId);

            if (existingIndex < 0)
            {
                if (stored.Id == 0)
                {
                    stored.Id = snapshot.NextCartId++;
                }

                snapshot.Carts.Add(stored);
            }
            else
            {
                stored.Id = snapshot.Carts[existingIndex].Id;
                snapshot.Carts[existingIndex] = stored;
            }

            return null;
        }, cancellationToken);
}

internal sealed class FileCartItemRepository : ICartItemRepository
{
    private readonly FileDatabaseStore _store;

    public FileCartItemRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<CartItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.CartItems.SingleOrDefault(x => x.Id == itemId)), cancellationToken);

    public Task<IReadOnlyCollection<CartItem>> GetByCartIdAsync(long cartId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.CartItems.Where(x => x.CartId == cartId).OrderBy(x => x.Id)),
            cancellationToken);

    public Task<CartItem> AddAsync(CartItem item, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(item, nameof(item));
            EnsureCart(snapshot, item.CartId);
            EnsureProduct(snapshot, item.ProductId);

            var stored = Clone(item);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextCartItemId++;
            }

            snapshot.CartItems.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(CartItem item, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(item, nameof(item));
            ValidatePositiveId(item.Id, nameof(item.Id));
            EnsureCart(snapshot, item.CartId);
            EnsureProduct(snapshot, item.ProductId);

            var index = snapshot.CartItems.FindIndex(x => x.Id == item.Id);
            if (index < 0)
            {
                throw new NotFoundException("Позиция корзины не найдена.");
            }

            snapshot.CartItems[index] = Clone(item);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long productId, long cartId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            snapshot.CartItems.RemoveAll(x => x.ProductId == productId && x.CartId == cartId);
            return null;
        }, cancellationToken);
}

internal sealed class FileOrderRepository : IOrderRepository
{
    private readonly FileDatabaseStore _store;

    public FileOrderRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(order, nameof(order));
            EnsureUserExists(snapshot, order.UserId);
            EnsureStore(snapshot, order.StoreId);
            EnsureAddress(snapshot, order.AddressId);
            EnsureCourierExistsIfProvided(snapshot, order.CourierId);

            var stored = Clone(order);
            stored.Items = [];
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextOrderId++;
            }

            snapshot.Orders.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Orders.SingleOrDefault(x => x.Id == orderId)), cancellationToken);

    public Task<IReadOnlyCollection<Order>> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.Orders.Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAtUtc)),
            cancellationToken);

    public Task<IReadOnlyCollection<Order>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.Orders.Where(x => x.StoreId == storeId).OrderByDescending(x => x.CreatedAtUtc)),
            cancellationToken);

    public Task<IReadOnlyCollection<Order>> GetByDeliveryTypeAndStatusesAsync(
        DeliveryType deliveryType,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(
                snapshot.Orders
                    .Where(x => x.DeliveryType == deliveryType && statuses.Contains(x.Status))
                    .OrderByDescending(x => x.CreatedAtUtc)),
            cancellationToken);

    public Task<IReadOnlyCollection<Order>> GetByCourierIdAndStatusesAsync(
        long courierId,
        IReadOnlyCollection<OrderStatus> statuses,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(
                snapshot.Orders
                    .Where(x => x.CourierId == courierId && statuses.Contains(x.Status))
                    .OrderByDescending(x => x.CreatedAtUtc)),
            cancellationToken);

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(order, nameof(order));
            ValidatePositiveId(order.Id, nameof(order.Id));
            EnsureUserExists(snapshot, order.UserId);
            EnsureStore(snapshot, order.StoreId);
            EnsureAddress(snapshot, order.AddressId);
            EnsureCourierExistsIfProvided(snapshot, order.CourierId);

            var index = snapshot.Orders.FindIndex(x => x.Id == order.Id);
            if (index < 0)
            {
                throw new NotFoundException("Заказ не найден.");
            }

            var stored = Clone(order);
            stored.Items = [];
            snapshot.Orders[index] = stored;
            return null;
        }, cancellationToken);
}

internal sealed class FileOrderItemRepository : IOrderItemRepository
{
    private readonly FileDatabaseStore _store;

    public FileOrderItemRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<OrderItem?> GetByIdAsync(long itemId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.OrderItems.SingleOrDefault(x => x.Id == itemId)), cancellationToken);

    public Task<IReadOnlyCollection<OrderItem>> GetByOrderIdAsync(long orderId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.OrderItems.Where(x => x.OrderId == orderId).OrderBy(x => x.Id)),
            cancellationToken);

    public Task<IReadOnlyCollection<OrderItem>> GetByOrderIdsAsync(
        IReadOnlyCollection<long> orderIds,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(
                snapshot.OrderItems
                    .Where(x => orderIds.Contains(x.OrderId))
                    .OrderBy(x => x.OrderId)
                    .ThenBy(x => x.Id)),
            cancellationToken);

    public Task<OrderItem> AddAsync(OrderItem item, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(item, nameof(item));
            EnsureOrder(snapshot, item.OrderId);
            EnsureProduct(snapshot, item.ProductId);

            var stored = Clone(item);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextOrderItemId++;
            }

            snapshot.OrderItems.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(OrderItem item, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(item, nameof(item));
            ValidatePositiveId(item.Id, nameof(item.Id));
            EnsureOrder(snapshot, item.OrderId);
            EnsureProduct(snapshot, item.ProductId);

            var index = snapshot.OrderItems.FindIndex(x => x.Id == item.Id);
            if (index < 0)
            {
                throw new NotFoundException("Позиция заказа не найдена.");
            }

            snapshot.OrderItems[index] = Clone(item);
            return null;
        }, cancellationToken);
}

internal sealed class FileReviewRepository : IReviewRepository
{
    private readonly FileDatabaseStore _store;

    public FileReviewRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Review?> GetByIdAsync(long reviewId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Reviews.SingleOrDefault(x => x.Id == reviewId)), cancellationToken);

    public Task<IReadOnlyCollection<Review>> GetByProductIdAsync(
        long productId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.Reviews.Where(x => x.ProductId == productId).OrderByDescending(x => x.CreatedAtUtc)),
            cancellationToken);

    public Task<Review?> GetByUserAndProductAsync(
        long userId,
        long productId,
        CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => Clone(snapshot.Reviews.SingleOrDefault(x => x.UserId == userId && x.ProductId == productId)),
            cancellationToken);

    public Task<Review> AddAsync(Review review, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(review, nameof(review));
            EnsureUserExists(snapshot, review.UserId);
            EnsureProduct(snapshot, review.ProductId);

            if (snapshot.Reviews.Any(x => x.UserId == review.UserId && x.ProductId == review.ProductId))
            {
                ThrowUniqueConstraint();
            }

            var stored = Clone(review);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextReviewId++;
            }

            snapshot.Reviews.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Review review, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(review, nameof(review));
            ValidatePositiveId(review.Id, nameof(review.Id));
            EnsureUserExists(snapshot, review.UserId);
            EnsureProduct(snapshot, review.ProductId);

            if (snapshot.Reviews.Any(x => x.Id != review.Id && x.UserId == review.UserId && x.ProductId == review.ProductId))
            {
                ThrowUniqueConstraint();
            }

            var index = snapshot.Reviews.FindIndex(x => x.Id == review.Id);
            if (index < 0)
            {
                throw new NotFoundException("Отзыв не найден.");
            }

            snapshot.Reviews[index] = Clone(review);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long reviewId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            snapshot.Reviews.RemoveAll(x => x.Id == reviewId);
            return null;
        }, cancellationToken);
}

internal sealed class FileCourierRepository : ICourierRepository
{
    private readonly FileDatabaseStore _store;

    public FileCourierRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Courier?> GetByIdAsync(long courierId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Couriers.SingleOrDefault(x => x.Id == courierId)), cancellationToken);

    public Task<Courier?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Couriers.SingleOrDefault(x => x.UserId == userId)), cancellationToken);

    public Task<IReadOnlyCollection<Courier>> GetCouriersAsync(CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => CloneCollection(snapshot.Couriers.OrderBy(x => x.Id)), cancellationToken);

    public Task<Courier> AddAsync(Courier courier, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(courier, nameof(courier));
            EnsureUserExists(snapshot, courier.UserId);
            if (snapshot.Couriers.Any(x => x.UserId == courier.UserId))
            {
                ThrowUniqueConstraint();
            }

            var stored = Clone(courier);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextCourierId++;
            }

            snapshot.Couriers.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Courier courier, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(courier, nameof(courier));
            ValidatePositiveId(courier.Id, nameof(courier.Id));
            EnsureUserExists(snapshot, courier.UserId);
            if (snapshot.Couriers.Any(x => x.Id != courier.Id && x.UserId == courier.UserId))
            {
                ThrowUniqueConstraint();
            }

            var index = snapshot.Couriers.FindIndex(x => x.Id == courier.Id);
            if (index < 0)
            {
                throw new NotFoundException("Курьер не найден.");
            }

            snapshot.Couriers[index] = Clone(courier);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long courierId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            foreach (var order in snapshot.Orders.Where(x => x.CourierId == courierId))
            {
                order.CourierId = null;
            }

            snapshot.Couriers.RemoveAll(x => x.Id == courierId);
            return null;
        }, cancellationToken);
}

internal sealed class FileManagerRepository : IManagerRepository
{
    private readonly FileDatabaseStore _store;

    public FileManagerRepository(FileDatabaseStore store)
    {
        _store = store;
    }

    public Task<Manager?> GetByIdAsync(long managerId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Managers.SingleOrDefault(x => x.Id == managerId)), cancellationToken);

    public Task<Manager?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(snapshot => Clone(snapshot.Managers.SingleOrDefault(x => x.UserId == userId)), cancellationToken);

    public Task<IReadOnlyCollection<Manager>> GetByStoreIdAsync(long storeId, CancellationToken cancellationToken = default) =>
        _store.ReadAsync(
            snapshot => CloneCollection(snapshot.Managers.Where(x => x.StoreId == storeId).OrderBy(x => x.Id)),
            cancellationToken);

    public Task<Manager> AddAsync(Manager manager, CancellationToken cancellationToken = default) =>
        _store.WriteAsync(snapshot =>
        {
            ValidateEntity(manager, nameof(manager));
            EnsureUserExists(snapshot, manager.UserId);
            EnsureStore(snapshot, manager.StoreId);
            if (snapshot.Managers.Any(x => x.UserId == manager.UserId))
            {
                ThrowUniqueConstraint();
            }

            var stored = Clone(manager);
            if (stored.Id == 0)
            {
                stored.Id = snapshot.NextManagerId++;
            }

            snapshot.Managers.Add(stored);
            return Clone(stored);
        }, cancellationToken);

    public Task UpdateAsync(Manager manager, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            ValidateEntity(manager, nameof(manager));
            ValidatePositiveId(manager.Id, nameof(manager.Id));
            EnsureUserExists(snapshot, manager.UserId);
            EnsureStore(snapshot, manager.StoreId);
            if (snapshot.Managers.Any(x => x.Id != manager.Id && x.UserId == manager.UserId))
            {
                ThrowUniqueConstraint();
            }

            var index = snapshot.Managers.FindIndex(x => x.Id == manager.Id);
            if (index < 0)
            {
                throw new NotFoundException("Менеджер не найден.");
            }

            snapshot.Managers[index] = Clone(manager);
            return null;
        }, cancellationToken);

    public Task DeleteAsync(long managerId, CancellationToken cancellationToken = default) =>
        _store.WriteAsync<object?>(snapshot =>
        {
            snapshot.Managers.RemoveAll(x => x.Id == managerId);
            return null;
        }, cancellationToken);
}

internal static class FileSnapshotValidation
{
    public static void EnsureUserExists(FileDatabaseSnapshot snapshot, long userId)
    {
        if (snapshot.Users.All(x => x.Id != userId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureCategory(FileDatabaseSnapshot snapshot, long categoryId)
    {
        if (snapshot.Categories.All(x => x.Id != categoryId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureStore(FileDatabaseSnapshot snapshot, long storeId)
    {
        if (snapshot.Stores.All(x => x.Id != storeId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureProduct(FileDatabaseSnapshot snapshot, long productId)
    {
        if (snapshot.Products.All(x => x.Id != productId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureCart(FileDatabaseSnapshot snapshot, long cartId)
    {
        if (snapshot.Carts.All(x => x.Id != cartId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureOrder(FileDatabaseSnapshot snapshot, long orderId)
    {
        if (snapshot.Orders.All(x => x.Id != orderId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureAddress(FileDatabaseSnapshot snapshot, long addressId)
    {
        if (snapshot.Addresses.All(x => x.Id != addressId))
        {
            ThrowForeignKeyConstraint();
        }
    }

    public static void EnsureCourierExistsIfProvided(FileDatabaseSnapshot snapshot, long? courierId)
    {
        if (courierId.HasValue && snapshot.Couriers.All(x => x.Id != courierId.Value))
        {
            ThrowForeignKeyConstraint();
        }
    }
}
