using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Supermarket.Domain.Abstractions;
using Supermarket.Domain.Repositories;
using Supermarket.Domain.Services;
using Supermarket.Infrastructure.Configuration;
using Supermarket.Infrastructure.DataAccess;
using Supermarket.Infrastructure.DataAccess.FileSystem;
using Supermarket.Infrastructure.DataAccess.Repositories;
using Supermarket.Infrastructure.DataAccess.Services;
using Supermarket.Infrastructure.Services;

namespace Supermarket.Infrastructure.DependencyInjection;

public static class SupermarketServiceCollectionExtensions
{
    public static IServiceCollection AddSupermarketApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return services
            .AddSupermarketDomainServices()
            .AddSupermarketInfrastructure(configuration);
    }

    public static IServiceCollection AddSupermarketDomainServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IStaffService, StaffService>();
        services.AddScoped<IStoreService, StoreService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IPromotionService, PromotionService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<ICourierService, CourierService>();
        services.AddScoped<IManagerService, ManagerService>();

        return services;
    }

    public static IServiceCollection AddSupermarketInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var dataAccessSection = configuration.GetSection(DataAccessOptions.SectionName);
        var provider = string.IsNullOrWhiteSpace(dataAccessSection["Provider"])
            ? "Postgres"
            : dataAccessSection["Provider"]!.Trim();
        var fileSystemDataPath = dataAccessSection["FileSystem:DataPath"];

        services.Configure<DataAccessOptions>(options =>
        {
            options.Provider = provider;
            if (!string.IsNullOrWhiteSpace(fileSystemDataPath))
            {
                options.FileSystem.DataPath = fileSystemDataPath;
            }
        });

        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("ConnectionStrings:Redis is not configured.");

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var configuration = ConfigurationOptions.Parse(redisConnectionString);
            configuration.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(configuration);
        });

        services.AddScoped<SupermarketDatabaseInitializer>();

        services.AddScoped<IClock, SystemClock>();
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IOrderSettings>(_ =>
        {
            var section = configuration.GetSection(OrderSettingsOptions.SectionName);
            var minutesText = section["PaymentTimeoutMinutes"];
            var minutes = int.TryParse(minutesText, out var parsedMinutes) ? parsedMinutes : 10;

            return new ConfiguredOrderSettings(new OrderSettingsOptions
            {
                PaymentTimeoutMinutes = minutes
            });
        });
        services.AddScoped<ICacheRepository, RedisCacheRepository>();

        if (provider.Equals("FileSystem", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSupermarketFileSystemDataAccess();
        }
        else if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        {
            var postgresConnectionString = configuration.GetConnectionString("Postgres")
                ?? throw new InvalidOperationException("ConnectionStrings:Postgres is not configured.");

            services.AddDbContext<SupermarketDbContext>(options => options.UseNpgsql(postgresConnectionString));
            services.AddSupermarketPostgresDataAccess();
        }
        else
        {
            throw new InvalidOperationException(
                $"Неподдерживаемый провайдер DataAccess: '{provider}'. Ожидается Postgres или FileSystem.");
        }

        return services;
    }

    private static IServiceCollection AddSupermarketPostgresDataAccess(this IServiceCollection services)
    {
        services.AddScoped<IDataAccessInitializer, EfDataAccessInitializer>();
        services.AddScoped<ITransactionManager, EfTransactionManager>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAddressRepository, AddressRepository>();
        services.AddScoped<IStoreRepository, StoreRepository>();
        services.AddScoped<ICartItemRepository, CartItemRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderItemRepository, OrderItemRepository>();
        services.AddScoped<ICourierRepository, CourierRepository>();
        services.AddScoped<IManagerRepository, ManagerRepository>();
        services.AddScoped<IPromotionRepository, PromotionRepository>();

        services.AddScoped<CategoryRepository>();
        services.AddScoped<ICategoryRepository>(serviceProvider =>
            new CachedCategoryRepository(
                serviceProvider.GetRequiredService<CategoryRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<ProductRepository>();
        services.AddScoped<IProductRepository>(serviceProvider =>
            new CachedProductRepository(
                serviceProvider.GetRequiredService<ProductRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<StoreProductRepository>();
        services.AddScoped<IStoreProductRepository>(serviceProvider =>
            new CachedStoreProductRepository(
                serviceProvider.GetRequiredService<StoreProductRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<ReviewRepository>();
        services.AddScoped<IReviewRepository>(serviceProvider =>
            new CachedReviewRepository(
                serviceProvider.GetRequiredService<ReviewRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<CartRepository>();
        services.AddScoped<ICartRepository>(serviceProvider =>
            new CachedCartRepository(
                serviceProvider.GetRequiredService<CartRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        return services;
    }

    private static IServiceCollection AddSupermarketFileSystemDataAccess(this IServiceCollection services)
    {
        services.AddSingleton<FileDatabaseStore>();
        services.AddScoped<IDataAccessInitializer, FileDataAccessInitializer>();
        services.AddScoped<ITransactionManager, FileTransactionManager>();

        services.AddScoped<IUserRepository, FileUserRepository>();
        services.AddScoped<IAddressRepository, FileAddressRepository>();
        services.AddScoped<IStoreRepository, FileStoreRepository>();
        services.AddScoped<ICartItemRepository, FileCartItemRepository>();
        services.AddScoped<IOrderRepository, FileOrderRepository>();
        services.AddScoped<IOrderItemRepository, FileOrderItemRepository>();
        services.AddScoped<ICourierRepository, FileCourierRepository>();
        services.AddScoped<IManagerRepository, FileManagerRepository>();
        services.AddScoped<IPromotionRepository, FilePromotionRepository>();

        services.AddScoped<FileCategoryRepository>();
        services.AddScoped<ICategoryRepository>(serviceProvider =>
            new CachedCategoryRepository(
                serviceProvider.GetRequiredService<FileCategoryRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<FileProductRepository>();
        services.AddScoped<IProductRepository>(serviceProvider =>
            new CachedProductRepository(
                serviceProvider.GetRequiredService<FileProductRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<FileStoreProductRepository>();
        services.AddScoped<IStoreProductRepository>(serviceProvider =>
            new CachedStoreProductRepository(
                serviceProvider.GetRequiredService<FileStoreProductRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<FileReviewRepository>();
        services.AddScoped<IReviewRepository>(serviceProvider =>
            new CachedReviewRepository(
                serviceProvider.GetRequiredService<FileReviewRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        services.AddScoped<FileCartRepository>();
        services.AddScoped<ICartRepository>(serviceProvider =>
            new CachedCartRepository(
                serviceProvider.GetRequiredService<FileCartRepository>(),
                serviceProvider.GetRequiredService<ICacheRepository>()));

        return services;
    }
}
