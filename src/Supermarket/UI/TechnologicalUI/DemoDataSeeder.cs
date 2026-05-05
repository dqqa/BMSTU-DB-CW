using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;
using Supermarket.Domain.Services;

namespace Supermarket.TechnologicalUI;

public sealed class DemoDataSeeder
{
    private readonly IAddressRepository _addressRepository;
    private readonly IAuthService _authService;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ICourierRepository _courierRepository;
    private readonly IManagerRepository _managerRepository;
    private readonly IManagerService _managerService;
    private readonly IProductRepository _productRepository;
    private readonly IProductService _productService;
    private readonly IStoreProductRepository _storeProductRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUserService _userService;

    public DemoDataSeeder(
        IAddressRepository addressRepository,
        IAuthService authService,
        ICategoryRepository categoryRepository,
        ICourierRepository courierRepository,
        IManagerRepository managerRepository,
        IManagerService managerService,
        IProductRepository productRepository,
        IProductService productService,
        IStoreProductRepository storeProductRepository,
        IStoreRepository storeRepository,
        IUserRepository userRepository,
        IUserService userService)
    {
        _addressRepository = addressRepository;
        _authService = authService;
        _categoryRepository = categoryRepository;
        _courierRepository = courierRepository;
        _managerRepository = managerRepository;
        _managerService = managerService;
        _productRepository = productRepository;
        _productService = productService;
        _storeProductRepository = storeProductRepository;
        _storeRepository = storeRepository;
        _userRepository = userRepository;
        _userService = userService;
    }

    public async Task<DemoSeedSnapshot> SeedAsync(CancellationToken cancellationToken = default)
    {
        var category = await EnsureCategoryAsync("Молочные продукты", cancellationToken);
        var store = await EnsureStoreAsync(cancellationToken);

        var milk = await EnsureProductAsync(
            category.Id,
            "Молоко 3.2%",
            109.90m,
            "шт",
            5m,
            cancellationToken);
        var juice = await EnsureProductAsync(
            category.Id,
            "Апельсиновый сок",
            149.00m,
            "шт",
            0m,
            cancellationToken);

        await EnsureInventoryAsync(store.Id, milk.Id, 120, cancellationToken);
        await EnsureInventoryAsync(store.Id, juice.Id, 80, cancellationToken);

        var adminUser = await EnsureUserAsync(
            "Алина Администратор",
            "admin@supermarket.local",
            "admin",
            "StrongPass1",
            cancellationToken);
        var customer = await EnsureUserAsync(
            "Иван Покупатель",
            "customer@supermarket.local",
            "customer",
            "StrongPass1",
            cancellationToken);
        var managerUser = await EnsureUserAsync(
            "Мария Менеджер",
            "manager@supermarket.local",
            "manager",
            "StrongPass1",
            cancellationToken);
        var courierUser = await EnsureUserAsync(
            "Кирилл Курьер",
            "courier@supermarket.local",
            "courier",
            "StrongPass1",
            cancellationToken);

        if (adminUser.Role != UserRole.Administrator)
        {
            adminUser = await _userService.UpdateUserRoleAsync(
                adminUser.Id,
                UserRole.Administrator,
                cancellationToken);
        }

        if (managerUser.Role != UserRole.Manager)
        {
            managerUser = await _userService.UpdateUserRoleAsync(managerUser.Id, UserRole.Manager, cancellationToken);
        }

        var address = await EnsureAddressAsync(customer.Id, cancellationToken);
        var manager = await EnsureManagerAsync(managerUser.Id, store.Id, cancellationToken);
        var courier = await EnsureCourierAsync(courierUser.Id, cancellationToken);

        return new DemoSeedSnapshot(
            adminUser.Id,
            customer.Id,
            address.Id,
            managerUser.Id,
            manager.Id,
            courierUser.Id,
            courier.Id,
            store.Id,
            category.Id,
            milk.Id,
            juice.Id);
    }

    private async Task<Category> EnsureCategoryAsync(string name, CancellationToken cancellationToken)
    {
        var existing = (await _categoryRepository.GetCategoriesAsync(cancellationToken))
            .SingleOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return existing;
        }

        return await _categoryRepository.AddAsync(new Category { Name = name }, cancellationToken);
    }

    private async Task<Store> EnsureStoreAsync(CancellationToken cancellationToken)
    {
        const string address = "г. Москва, ул. Примерная, д. 10";

        var existing = (await _storeRepository.GetAllAsync(cancellationToken))
            .SingleOrDefault(x => string.Equals(x.Address, address, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return existing;
        }

        return await _storeRepository.AddAsync(
            new Store
            {
                Address = address,
                Area = 420.5m,
                PhoneNumber = "+7-999-000-11-22"
            },
            cancellationToken);
    }

    private async Task<Product> EnsureProductAsync(
        long categoryId,
        string name,
        decimal price,
        string units,
        decimal discount,
        CancellationToken cancellationToken)
    {
        var existing = (await _productRepository.GetProductsAsync(cancellationToken))
            .SingleOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            if (existing.CategoryId != categoryId ||
                existing.Price != price ||
                existing.Units != units ||
                existing.Discount != discount)
            {
                existing.CategoryId = categoryId;
                existing.Price = price;
                existing.Units = units;
                existing.Discount = discount;
                existing = await _productService.UpdateProductAsync(existing, cancellationToken);
            }

            return existing;
        }

        return await _productService.CreateProductAsync(
            new Product
            {
                CategoryId = categoryId,
                Name = name,
                Price = price,
                Units = units,
                Discount = discount
            },
            cancellationToken);
    }

    private async Task EnsureInventoryAsync(
        long storeId,
        long productId,
        double quantity,
        CancellationToken cancellationToken)
    {
        var existing = await _storeProductRepository.GetStoreProductAsync(storeId, productId, cancellationToken);

        if (existing is null)
        {
            await _storeProductRepository.AddAsync(
                new StoreProduct
                {
                    StoreId = storeId,
                    ProductId = productId,
                    Quantity = quantity
                },
                cancellationToken);

            return;
        }

        existing.Quantity = quantity;
        await _storeProductRepository.UpdateAsync(existing, cancellationToken);
    }

    private async Task<User> EnsureUserAsync(
        string fullName,
        string email,
        string login,
        string password,
        CancellationToken cancellationToken)
    {
        var existing = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var user = await _authService.RegisterAsync(
            new RegisterUserRequest(fullName, email, login, password),
            cancellationToken);

        return await _userRepository.GetByIdAsync(user.Id, cancellationToken)
            ?? throw new InvalidOperationException("Не удалось загрузить только что созданного пользователя.");
    }

    private async Task<Address> EnsureAddressAsync(long userId, CancellationToken cancellationToken)
    {
        var existing = (await _addressRepository.GetByUserIdAsync(userId, cancellationToken))
            .SingleOrDefault(x =>
                x.City == "Москва" &&
                x.Street == "Тверская" &&
                x.House == "15" &&
                x.Apartment == "21");

        if (existing is not null)
        {
            return existing;
        }

        return await _addressRepository.AddAsync(
            new Address
            {
                UserId = userId,
                City = "Москва",
                Street = "Тверская",
                House = "15",
                Apartment = "21",
                PostalCode = "125009"
            },
            cancellationToken);
    }

    private async Task<Manager> EnsureManagerAsync(long userId, long storeId, CancellationToken cancellationToken)
    {
        var existing = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existing is not null)
        {
            if (existing.StoreId != storeId)
            {
                existing.StoreId = storeId;
                existing = await _managerService.UpdateManagerAsync(existing, cancellationToken);
            }

            return existing;
        }

        return await _managerService.CreateManagerAsync(
            new Manager
            {
                UserId = userId,
                StoreId = storeId
            },
            cancellationToken);
    }

    private async Task<Courier> EnsureCourierAsync(long userId, CancellationToken cancellationToken)
    {
        var existing = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        return await _courierRepository.AddAsync(new Courier { UserId = userId }, cancellationToken);
    }
}
