using Supermarket.Domain.Entities;

namespace Supermarket.Infrastructure.DataAccess.FileSystem;

internal sealed class FileDatabaseSnapshot
{
    public long NextUserId { get; set; } = 1;

    public long NextAddressId { get; set; } = 1;

    public long NextCategoryId { get; set; } = 1;

    public long NextStoreId { get; set; } = 1;

    public long NextProductId { get; set; } = 1;

    public long NextPromotionId { get; set; } = 1;

    public long NextCartId { get; set; } = 1;

    public long NextCartItemId { get; set; } = 1;

    public long NextOrderId { get; set; } = 1;

    public long NextOrderItemId { get; set; } = 1;

    public long NextReviewId { get; set; } = 1;

    public long NextCourierId { get; set; } = 1;

    public long NextManagerId { get; set; } = 1;

    public List<User> Users { get; set; } = [];

    public List<Address> Addresses { get; set; } = [];

    public List<Category> Categories { get; set; } = [];

    public List<Store> Stores { get; set; } = [];

    public List<Product> Products { get; set; } = [];

    public List<Promotion> Promotions { get; set; } = [];

    public List<FileProductPromotionAssignment> ProductPromotions { get; set; } = [];

    public List<StoreProduct> StoreProducts { get; set; } = [];

    public List<Cart> Carts { get; set; } = [];

    public List<CartItem> CartItems { get; set; } = [];

    public List<Order> Orders { get; set; } = [];

    public List<OrderItem> OrderItems { get; set; } = [];

    public List<Review> Reviews { get; set; } = [];

    public List<Courier> Couriers { get; set; } = [];

    public List<Manager> Managers { get; set; } = [];
}
