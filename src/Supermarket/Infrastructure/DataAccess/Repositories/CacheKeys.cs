namespace Supermarket.Infrastructure.DataAccess.Repositories;

internal static class CacheKeys
{
    public static string Category(long categoryId) => $"categories:id:{categoryId}";

    public static string Categories() => "categories:all";

    public static string Product(long productId) => $"products:id:{productId}";

    public static string Products() => "products:all";

    public static string ProductsByCategory(long categoryId) => $"products:category:{categoryId}";

    public static string StoreProduct(long storeId, long productId) => $"store-products:store:{storeId}:product:{productId}";

    public static string StoreProductsByStore(long storeId) => $"store-products:store:{storeId}";

    public static string StoreProductsByProduct(long productId) => $"store-products:product:{productId}";

    public static string Review(long reviewId) => $"reviews:id:{reviewId}";

    public static string ReviewsByProduct(long productId) => $"reviews:product:{productId}";

    public static string ReviewByUserAndProduct(long userId, long productId) =>
        $"reviews:user:{userId}:product:{productId}";

    public static string Cart(long userId) => $"carts:user:{userId}";
}
