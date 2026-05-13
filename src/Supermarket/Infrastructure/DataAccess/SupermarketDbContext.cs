using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Enums;
using Supermarket.Infrastructure.DataAccess.Entities;

namespace Supermarket.Infrastructure.DataAccess;

public sealed class SupermarketDbContext : DbContext
{
    public SupermarketDbContext(DbContextOptions<SupermarketDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<AddressEntity> Addresses => Set<AddressEntity>();

    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();

    public DbSet<StoreEntity> Stores => Set<StoreEntity>();

    public DbSet<ProductEntity> Products => Set<ProductEntity>();

    public DbSet<PromotionEntity> Promotions => Set<PromotionEntity>();

    public DbSet<ProductPromotionEntity> ProductPromotions => Set<ProductPromotionEntity>();

    public DbSet<StoreProductEntity> StoreProducts => Set<StoreProductEntity>();

    public DbSet<CartEntity> Carts => Set<CartEntity>();

    public DbSet<CartItemEntity> CartItems => Set<CartItemEntity>();

    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    public DbSet<OrderItemEntity> OrderItems => Set<OrderItemEntity>();

    public DbSet<ReviewEntity> Reviews => Set<ReviewEntity>();

    public DbSet<CourierEntity> Couriers => Set<CourierEntity>();

    public DbSet<ManagerEntity> Managers => Set<ManagerEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureAddresses(modelBuilder);
        ConfigureCategories(modelBuilder);
        ConfigureStores(modelBuilder);
        ConfigureProducts(modelBuilder);
        ConfigurePromotions(modelBuilder);
        ConfigureProductPromotions(modelBuilder);
        ConfigureStoreProducts(modelBuilder);
        ConfigureCarts(modelBuilder);
        ConfigureCartItems(modelBuilder);
        ConfigureOrders(modelBuilder);
        ConfigureOrderItems(modelBuilder);
        ConfigureReviews(modelBuilder);
        ConfigureCouriers(modelBuilder);
        ConfigureManagers(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<UserEntity>();
        entity.ToTable("users");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.Email).IsUnique();
        entity.HasIndex(x => x.Login).IsUnique();
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
        entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Login).HasColumnName("login").HasMaxLength(100).IsRequired();
        entity.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Role).HasColumnName("role").HasConversion<int>().IsRequired();
        entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(20);
    }

    private static void ConfigureAddresses(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AddressEntity>();
        entity.ToTable("addresses");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        entity.Property(x => x.City).HasColumnName("city").HasMaxLength(100).IsRequired();
        entity.Property(x => x.Street).HasColumnName("street").HasMaxLength(255).IsRequired();
        entity.Property(x => x.House).HasColumnName("house").HasMaxLength(20).IsRequired();
        entity.Property(x => x.Apartment).HasColumnName("apartment").HasMaxLength(20);
        entity.Property(x => x.PostalCode).HasColumnName("postal_code").HasMaxLength(10).IsRequired();
        entity.HasOne(x => x.User)
            .WithMany(x => x.Addresses)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCategories(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CategoryEntity>();
        entity.ToTable("categories");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.Name).IsUnique();
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
    }

    private static void ConfigureStores(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<StoreEntity>();
        entity.ToTable("stores");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.Address).HasColumnName("address").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Area).HasColumnName("area").HasPrecision(10, 2).IsRequired();
        entity.Property(x => x.PhoneNumber).HasColumnName("phone_number").HasMaxLength(20);
    }

    private static void ConfigureProducts(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ProductEntity>();
        entity.ToTable("products");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.CategoryId).HasColumnName("category_id").IsRequired();
        entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Price).HasColumnName("price").HasPrecision(10, 2).IsRequired();
        entity.Property(x => x.Units).HasColumnName("units").HasMaxLength(50).IsRequired();
        entity.Property(x => x.Discount).HasColumnName("discount").HasPrecision(5, 2).IsRequired();
        entity.HasOne(x => x.Category)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurePromotions(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PromotionEntity>();
        entity.ToTable("promotions");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000).IsRequired();
        entity.Property(x => x.BadgeText).HasColumnName("badge_text").HasMaxLength(100).IsRequired();
        entity.Property(x => x.StartsAtUtc).HasColumnName("starts_at_utc").IsRequired();
        entity.Property(x => x.EndsAtUtc).HasColumnName("ends_at_utc").IsRequired();
    }

    private static void ConfigureProductPromotions(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ProductPromotionEntity>();
        entity.ToTable("product_promotions");
        entity.HasKey(x => new { x.ProductId, x.PromotionId });
        entity.Property(x => x.ProductId).HasColumnName("product_id");
        entity.Property(x => x.PromotionId).HasColumnName("promotion_id");
        entity.HasOne(x => x.Product)
            .WithMany(x => x.Promotions)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Promotion)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.PromotionId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureStoreProducts(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<StoreProductEntity>();
        entity.ToTable("store_products");
        entity.HasKey(x => new { x.StoreId, x.ProductId });
        entity.Property(x => x.StoreId).HasColumnName("store_id");
        entity.Property(x => x.ProductId).HasColumnName("product_id");
        entity.Property(x => x.Quantity).HasColumnName("quantity").IsRequired();
        entity.HasOne(x => x.Store)
            .WithMany(x => x.StoreProducts)
            .HasForeignKey(x => x.StoreId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Product)
            .WithMany(x => x.StoreProducts)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCarts(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CartEntity>();
        entity.ToTable("carts");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.UserId).IsUnique();
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        entity.HasOne(x => x.User)
            .WithOne(x => x.Cart)
            .HasForeignKey<CartEntity>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCartItems(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CartItemEntity>();
        entity.ToTable("cart_items");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.CartId).HasColumnName("cart_id").IsRequired();
        entity.Property(x => x.ProductId).HasColumnName("product_id").IsRequired();
        entity.Property(x => x.Quantity).HasColumnName("quantity").IsRequired();
        entity.HasOne(x => x.Cart)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.CartId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureOrders(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OrderEntity>();
        entity.ToTable("orders");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        entity.Property(x => x.StoreId).HasColumnName("store_id").IsRequired();
        entity.Property(x => x.AddressId).HasColumnName("address_id").IsRequired();
        entity.Property(x => x.CourierId).HasColumnName("courier_id");
        entity.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        entity.Property(x => x.DeliveryType).HasColumnName("delivery_type").HasConversion<int>().IsRequired();
        entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        entity.Property(x => x.PayBeforeUtc).HasColumnName("pay_before_utc").IsRequired();
        entity.Property(x => x.DeliverAtUtc).HasColumnName("deliver_at_utc");
        entity.HasOne(x => x.User)
            .WithMany(x => x.Orders)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Store)
            .WithMany(x => x.Orders)
            .HasForeignKey(x => x.StoreId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Address)
            .WithMany(x => x.Orders)
            .HasForeignKey(x => x.AddressId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Courier)
            .WithMany(x => x.Orders)
            .HasForeignKey(x => x.CourierId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureOrderItems(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OrderItemEntity>();
        entity.ToTable("order_items");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.OrderId).HasColumnName("order_id").IsRequired();
        entity.Property(x => x.ProductId).HasColumnName("product_id").IsRequired();
        entity.Property(x => x.ProductName).HasColumnName("product_name").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Quantity).HasColumnName("quantity").IsRequired();
        entity.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(10, 2).IsRequired();
        entity.Property(x => x.Discount).HasColumnName("discount").HasPrecision(5, 2).IsRequired();
        entity.HasOne(x => x.Order)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureReviews(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ReviewEntity>();
        entity.ToTable("reviews");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        entity.Property(x => x.ProductId).HasColumnName("product_id").IsRequired();
        entity.Property(x => x.Text).HasColumnName("text").IsRequired();
        entity.Property(x => x.Rating).HasColumnName("rating").IsRequired();
        entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        entity.HasOne(x => x.User)
            .WithMany(x => x.Reviews)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Product)
            .WithMany(x => x.Reviews)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCouriers(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CourierEntity>();
        entity.ToTable("couriers");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.UserId).IsUnique();
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        entity.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureManagers(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ManagerEntity>();
        entity.ToTable("managers");
        entity.HasKey(x => x.Id);
        entity.HasIndex(x => x.UserId).IsUnique();
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        entity.Property(x => x.StoreId).HasColumnName("store_id").IsRequired();
        entity.Property(x => x.HiredAtUtc).HasColumnName("hired_at_utc").IsRequired();
        entity.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Store)
            .WithMany(x => x.Managers)
            .HasForeignKey(x => x.StoreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
