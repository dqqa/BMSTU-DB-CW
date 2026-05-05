using System.Globalization;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Repositories;
using Supermarket.Domain.Services;
using Supermarket.Infrastructure.DataAccess.Services;

namespace Supermarket.TechnologicalUI;

public sealed class TechnologicalConsoleApp
{
    private readonly IAddressRepository _addressRepository;
    private readonly IAuthService _authService;
    private readonly ICartService _cartService;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ICourierRepository _courierRepository;
    private readonly ICourierService _courierService;
    private readonly DemoDataSeeder _dataSeeder;
    private readonly SupermarketDatabaseInitializer _databaseInitializer;
    private readonly IManagerRepository _managerRepository;
    private readonly IManagerService _managerService;
    private readonly IOrderItemRepository _orderItemRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderService _orderService;
    private readonly IProductRepository _productRepository;
    private readonly IProductService _productService;
    private readonly IReviewRepository _reviewRepository;
    private readonly IReviewService _reviewService;
    private readonly IStoreProductRepository _storeProductRepository;
    private readonly IStoreRepository _storeRepository;
    private readonly IStoreService _storeService;
    private readonly IUserRepository _userRepository;
    private readonly IUserService _userService;

    public TechnologicalConsoleApp(
        IAddressRepository addressRepository,
        IAuthService authService,
        ICartService cartService,
        ICategoryRepository categoryRepository,
        ICourierRepository courierRepository,
        ICourierService courierService,
        DemoDataSeeder dataSeeder,
        SupermarketDatabaseInitializer databaseInitializer,
        IManagerRepository managerRepository,
        IManagerService managerService,
        IOrderItemRepository orderItemRepository,
        IOrderRepository orderRepository,
        IOrderService orderService,
        IProductRepository productRepository,
        IProductService productService,
        IReviewRepository reviewRepository,
        IReviewService reviewService,
        IStoreProductRepository storeProductRepository,
        IStoreRepository storeRepository,
        IStoreService storeService,
        IUserRepository userRepository,
        IUserService userService)
    {
        _addressRepository = addressRepository;
        _authService = authService;
        _cartService = cartService;
        _categoryRepository = categoryRepository;
        _courierRepository = courierRepository;
        _courierService = courierService;
        _dataSeeder = dataSeeder;
        _databaseInitializer = databaseInitializer;
        _managerRepository = managerRepository;
        _managerService = managerService;
        _orderItemRepository = orderItemRepository;
        _orderRepository = orderRepository;
        _orderService = orderService;
        _productRepository = productRepository;
        _productService = productService;
        _reviewRepository = reviewRepository;
        _reviewService = reviewService;
        _storeProductRepository = storeProductRepository;
        _storeRepository = storeRepository;
        _storeService = storeService;
        _userRepository = userRepository;
        _userService = userService;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        await _databaseInitializer.InitializeAsync(cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var choice = ReadMenuChoice(
                    "Главное меню",
                    [
                        "1 - Зарегистрироваться",
                        "2 - Войти",
                        "3 - Просмотреть каталог",
                        "4 - Поиск товара",
                        "5 - Карточка товара и отзывы",
                        "6 - Заполнить демонстрационные данные",
                        "0 - Выход"
                    ],
                    0,
                    6);

                switch (choice)
                {
                    case 1:
                        await RegisterAsync(cancellationToken);
                        break;
                    case 2:
                    {
                        var session = await LoginAsync(cancellationToken);
                        await RunAuthenticatedMenuAsync(session, cancellationToken);
                        break;
                    }
                    case 3:
                        await ShowCatalogAsync(cancellationToken);
                        break;
                    case 4:
                        await SearchProductsAsync(cancellationToken);
                        break;
                    case 5:
                        await ShowProductDetailsAsync(null, cancellationToken);
                        break;
                    case 6:
                        await SeedDemoDataAsync(cancellationToken);
                        break;
                    case 0:
                        return 0;
                }
            }
            catch (DomainException exception)
            {
                Console.WriteLine($"Ошибка домена: {exception.Message}");
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Ошибка: {exception.Message}");
            }

            Pause();
        }

        return 0;
    }

    private async Task RunAuthenticatedMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                switch (session.ActorRole)
                {
                    case ApplicationActorRole.Administrator:
                        if (await RunAdministratorMenuAsync(session, cancellationToken))
                        {
                            return;
                        }

                        break;
                    case ApplicationActorRole.Manager:
                        if (await RunManagerMenuAsync(session, cancellationToken))
                        {
                            return;
                        }

                        break;
                    case ApplicationActorRole.Courier:
                        if (await RunCourierMenuAsync(session, cancellationToken))
                        {
                            return;
                        }

                        break;
                    default:
                        if (await RunCustomerMenuAsync(session, cancellationToken))
                        {
                            return;
                        }

                        break;
                }
            }
            catch (DomainException exception)
            {
                Console.WriteLine($"Ошибка домена: {exception.Message}");
                Pause();
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Ошибка: {exception.Message}");
                Pause();
            }

            session = await ReloadSessionAsync(session.User.Id, cancellationToken);
        }
    }

    private async Task<bool> RunCustomerMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        var choice = ReadMenuChoice(
            $"Меню клиента: {session.User.FullName}",
            [
                "1 - Профиль",
                "2 - Каталог и поиск",
                "3 - Карточка товара и отзывы",
                "4 - Корзина",
                "5 - Адреса",
                "6 - Заказы",
                "0 - Выйти из аккаунта"
            ],
            0,
            6);

        switch (choice)
        {
            case 1:
                await RunProfileMenuAsync(session, cancellationToken);
                break;
            case 2:
                await RunCustomerCatalogMenuAsync(cancellationToken);
                break;
            case 3:
                await ShowProductDetailsAsync(session, cancellationToken);
                break;
            case 4:
                await RunCartMenuAsync(session, cancellationToken);
                break;
            case 5:
                await RunAddressMenuAsync(session, cancellationToken);
                break;
            case 6:
                await RunCustomerOrdersMenuAsync(session, cancellationToken);
                break;
            case 0:
                return true;
        }

        return false;
    }

    private async Task<bool> RunManagerMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        if (session.ManagerProfile is null)
        {
            Console.WriteLine("Для пользователя не найден профиль менеджера.");
            Pause();
            return true;
        }

        var choice = ReadMenuChoice(
            $"Меню менеджера: {session.User.FullName}",
            [
                "1 - Профиль менеджера",
                "2 - Заказы моего магазина",
                "3 - Каталог товаров",
                "4 - Остатки магазина",
                "5 - Модерация отзывов",
                "6 - Доставка заказов",
                "7 - Покупки как пользователь",
                "0 - Выйти из аккаунта"
            ],
            0,
            7);

        switch (choice)
        {
            case 1:
                await RunProfileMenuAsync(session, cancellationToken);
                break;
            case 2:
                await RunManagerOrdersMenuAsync(session.ManagerProfile, cancellationToken);
                break;
            case 3:
                await RunManagerProductsMenuAsync(cancellationToken);
                break;
            case 4:
                await RunInventoryMenuAsync(session.ManagerProfile, cancellationToken);
                break;
            case 5:
                await RunReviewModerationMenuAsync("Отзывы магазина", cancellationToken);
                break;
            case 6:
                await RunManagerDeliveryMenuAsync(session.ManagerProfile, cancellationToken);
                break;
            case 7:
                await RunShoppingMenuAsync(session, cancellationToken);
                break;
            case 0:
                return true;
        }

        return false;
    }

    private async Task<bool> RunCourierMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        if (session.CourierProfile is null)
        {
            Console.WriteLine("Для пользователя не найден профиль курьера.");
            Pause();
            return true;
        }

        var choice = ReadMenuChoice(
            $"Меню курьера: {session.User.FullName}",
            [
                "1 - Профиль курьера",
                "2 - Доступные заказы для доставки",
                "3 - Взять заказ в доставку",
                "4 - Мои активные доставки",
                "5 - Завершить доставку",
                "6 - Покупки как пользователь",
                "0 - Выйти из аккаунта"
            ],
            0,
            6);

        switch (choice)
        {
            case 1:
                await RunProfileMenuAsync(session, cancellationToken);
                break;
            case 2:
                await ShowCourierAvailableOrdersAsync(cancellationToken);
                break;
            case 3:
                await AssignOrderToCourierAsync(session.CourierProfile.Id, cancellationToken);
                break;
            case 4:
                await ShowCourierActiveOrdersAsync(session.CourierProfile.Id, cancellationToken);
                break;
            case 5:
                await CompleteCourierOrderAsync(session.CourierProfile.Id, cancellationToken);
                break;
            case 6:
                await RunShoppingMenuAsync(session, cancellationToken);
                break;
            case 0:
                return true;
        }

        return false;
    }

    private async Task<bool> RunAdministratorMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        var choice = ReadMenuChoice(
            $"Меню администратора: {session.User.FullName}",
            [
                "1 - Профиль администратора",
                "2 - Категории",
                "3 - Магазины",
                "4 - Товары",
                "5 - Модерация отзывов",
                "6 - Пользователи и роли",
                "7 - Профили сотрудников",
                "8 - Заполнить демонстрационные данные",
                "9 - Покупки как пользователь",
                "0 - Выйти из аккаунта"
            ],
            0,
            9);

        switch (choice)
        {
            case 1:
                await RunProfileMenuAsync(session, cancellationToken);
                break;
            case 2:
                await RunCategoriesMenuAsync(cancellationToken);
                break;
            case 3:
                await RunStoresMenuAsync(cancellationToken);
                break;
            case 4:
                await RunManagerProductsMenuAsync(cancellationToken);
                break;
            case 5:
                await RunReviewModerationMenuAsync("Модерация отзывов", cancellationToken);
                break;
            case 6:
                await RunUsersAndRolesMenuAsync(cancellationToken);
                break;
            case 7:
                await RunStaffProfilesMenuAsync(cancellationToken);
                break;
            case 8:
                await SeedDemoDataAsync(cancellationToken);
                break;
            case 9:
                await RunShoppingMenuAsync(session, cancellationToken);
                break;
            case 0:
                return true;
        }

        return false;
    }

    private async Task RunCustomerCatalogMenuAsync(CancellationToken cancellationToken)
    {
        var choice = ReadMenuChoice(
            "Каталог товаров",
            [
                "1 - Показать весь каталог",
                "2 - Поиск товара",
                "3 - Показать товары категории",
                "0 - Назад"
            ],
            0,
            3);

        switch (choice)
        {
            case 1:
                await ShowCatalogAsync(cancellationToken);
                break;
            case 2:
                await SearchProductsAsync(cancellationToken);
                break;
            case 3:
                await ShowProductsByCategoryAsync(cancellationToken);
                break;
        }
    }

    private async Task RunShoppingMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Покупки как пользователь",
                [
                    "1 - Каталог и поиск",
                    "2 - Карточка товара и отзывы",
                    "3 - Корзина",
                    "4 - Адреса",
                    "5 - Заказы",
                    "0 - Назад"
                ],
                0,
                5);

            switch (choice)
            {
                case 1:
                    await RunCustomerCatalogMenuAsync(cancellationToken);
                    break;
                case 2:
                    await ShowProductDetailsAsync(session, cancellationToken);
                    break;
                case 3:
                    await RunCartMenuAsync(session, cancellationToken);
                    break;
                case 4:
                    await RunAddressMenuAsync(session, cancellationToken);
                    break;
                case 5:
                    await RunCustomerOrdersMenuAsync(session, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunCartMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Корзина",
                [
                    "1 - Показать корзину",
                    "2 - Добавить товар",
                    "3 - Изменить количество",
                    "4 - Удалить товар",
                    "5 - Очистить корзину",
                    "0 - Назад"
                ],
                0,
                5);

            switch (choice)
            {
                case 1:
                    await ShowCartAsync(session.User.Id, cancellationToken);
                    break;
                case 2:
                    await AddProductToCartAsync(session.User.Id, cancellationToken);
                    break;
                case 3:
                    await UpdateCartItemAsync(session.User.Id, cancellationToken);
                    break;
                case 4:
                    await RemoveCartItemAsync(session.User.Id, cancellationToken);
                    break;
                case 5:
                    await _cartService.ClearCartAsync(session.User.Id, cancellationToken);
                    Console.WriteLine("Корзина очищена.");
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunAddressMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Адреса",
                [
                    "1 - Показать мои адреса",
                    "2 - Добавить адрес",
                    "3 - Изменить адрес",
                    "4 - Удалить адрес",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await ShowAddressesAsync(session.User.Id, cancellationToken);
                    break;
                case 2:
                    await AddAddressAsync(session.User.Id, cancellationToken);
                    break;
                case 3:
                    await UpdateAddressAsync(session.User.Id, cancellationToken);
                    break;
                case 4:
                    await DeleteAddressAsync(session.User.Id, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunCustomerOrdersMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Заказы клиента",
                [
                    "1 - Показать мои заказы",
                    "2 - Показать доступные магазины для текущей корзины",
                    "3 - Оформить заказ",
                    "4 - Подтвердить заказ",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await ShowUserOrdersAsync(session.User.Id, cancellationToken);
                    break;
                case 2:
                    await ShowAvailableStoresAsync(session.User.Id, cancellationToken);
                    break;
                case 3:
                    await CreateOrderAsync(session.User.Id, cancellationToken);
                    break;
                case 4:
                    await ConfirmOrderAsync(session.User.Id, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunManagerOrdersMenuAsync(Manager manager, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Заказы магазина",
                [
                    "1 - Показать заказы моего магазина",
                    "2 - Перевести заказ в статус \"Собирается\"",
                    "0 - Назад"
                ],
                0,
                2);

            switch (choice)
            {
                case 1:
                    await ShowStoreOrdersAsync(manager.StoreId, cancellationToken);
                    break;
                case 2:
                    await UpdateOrderStatusAsync(manager.StoreId, OrderStatus.Preparing, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunManagerProductsMenuAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Управление товарами",
                [
                    "1 - Показать каталог",
                    "2 - Создать товар",
                    "3 - Изменить товар",
                    "4 - Удалить товар",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await ShowCatalogAsync(cancellationToken);
                    break;
                case 2:
                    await CreateProductAsync(cancellationToken);
                    break;
                case 3:
                    await UpdateProductAsync(cancellationToken);
                    break;
                case 4:
                    await DeleteProductAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunInventoryMenuAsync(Manager manager, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Остатки магазина",
                [
                    "1 - Показать остатки",
                    "2 - Добавить или обновить остаток",
                    "3 - Удалить позицию",
                    "0 - Назад"
                ],
                0,
                3);

            switch (choice)
            {
                case 1:
                    await ShowStoreInventoryAsync(manager.StoreId, cancellationToken);
                    break;
                case 2:
                    await UpsertStoreInventoryAsync(manager.StoreId, cancellationToken);
                    break;
                case 3:
                    await DeleteStoreInventoryAsync(manager.StoreId, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunManagerDeliveryMenuAsync(Manager manager, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Доставка заказов магазина",
                [
                    "1 - Показать заказы на доставку",
                    "2 - Назначить курьера",
                    "3 - Завершить доставку",
                    "0 - Назад"
                ],
                0,
                3);

            switch (choice)
            {
                case 1:
                    await ShowManagerDeliveryOrdersAsync(manager.StoreId, cancellationToken);
                    break;
                case 2:
                    await AssignCourierToStoreOrderAsync(manager.StoreId, cancellationToken);
                    break;
                case 3:
                    await CompleteStoreDeliveryAsync(manager.StoreId, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunCategoriesMenuAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Категории",
                [
                    "1 - Показать категории",
                    "2 - Создать категорию",
                    "3 - Изменить категорию",
                    "4 - Удалить категорию",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await ShowCategoriesAsync(cancellationToken);
                    break;
                case 2:
                    await CreateCategoryAsync(cancellationToken);
                    break;
                case 3:
                    await UpdateCategoryAsync(cancellationToken);
                    break;
                case 4:
                    await DeleteCategoryAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunStoresMenuAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Магазины",
                [
                    "1 - Показать магазины",
                    "2 - Создать магазин",
                    "3 - Изменить магазин",
                    "4 - Удалить магазин",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await ShowStoresAsync(cancellationToken);
                    break;
                case 2:
                    await CreateStoreAsync(cancellationToken);
                    break;
                case 3:
                    await UpdateStoreAsync(cancellationToken);
                    break;
                case 4:
                    await DeleteStoreAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunUsersAndRolesMenuAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Пользователи и роли",
                [
                    "1 - Найти пользователя по логину",
                    "2 - Изменить роль пользователя",
                    "0 - Назад"
                ],
                0,
                2);

            switch (choice)
            {
                case 1:
                    await ShowUserByLoginAsync(cancellationToken);
                    break;
                case 2:
                    await UpdateUserRoleAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunStaffProfilesMenuAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Профили сотрудников",
                [
                    "1 - Создать или обновить менеджера",
                    "2 - Создать или обновить курьера",
                    "3 - Показать менеджеров магазина",
                    "4 - Показать курьеров",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await UpsertManagerProfileAsync(cancellationToken);
                    break;
                case 2:
                    await UpsertCourierProfileAsync(cancellationToken);
                    break;
                case 3:
                    await ShowManagersByStoreAsync(cancellationToken);
                    break;
                case 4:
                    await ShowCouriersAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RunReviewModerationMenuAsync(string title, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                title,
                [
                    "1 - Показать отзывы по товару",
                    "2 - Удалить отзыв",
                    "0 - Назад"
                ],
                0,
                2);

            switch (choice)
            {
                case 1:
                    await ShowProductDetailsAsync(null, cancellationToken);
                    break;
                case 2:
                    await DeleteReviewAsModeratorAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task RegisterAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Регистрация пользователя");
        var fullName = ReadRequiredString("ФИО");
        var email = ReadRequiredString("Email");
        var login = ReadRequiredString("Логин");
        var password = ReadRequiredString("Пароль");

        var user = await _authService.RegisterAsync(
            new RegisterUserRequest(fullName, email, login, password),
            cancellationToken);

        Console.WriteLine($"Пользователь зарегистрирован: Id={user.Id}, роль={user.Role}.");
    }

    private async Task<AuthenticatedSession> LoginAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Вход в систему");
        var email = ReadRequiredString("Email");
        var password = ReadRequiredString("Пароль");

        var userDto = await _authService.LoginAsync(new LoginRequest(email, password), cancellationToken);
        var session = await ReloadSessionAsync(userDto.Id, cancellationToken);
        Console.WriteLine($"Успешный вход: {session.User.FullName}. Актор: {session.ActorRole}.");
        return session;
    }

    private async Task<AuthenticatedSession> ReloadSessionAsync(long userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");
        var manager = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        var courier = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);

        return new AuthenticatedSession(
            user,
            ResolveActorRole(user, manager, courier),
            manager,
            courier);
    }

    private static ApplicationActorRole ResolveActorRole(User user, Manager? manager, Courier? courier)
    {
        if (user.Role == UserRole.Administrator)
        {
            return ApplicationActorRole.Administrator;
        }

        if (manager is not null)
        {
            return ApplicationActorRole.Manager;
        }

        if (courier is not null)
        {
            return ApplicationActorRole.Courier;
        }

        return ApplicationActorRole.Customer;
    }

    private async Task SeedDemoDataAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _dataSeeder.SeedAsync(cancellationToken);

        Console.WriteLine("Демонстрационные данные подготовлены.");
        Console.WriteLine($"Admin user id: {snapshot.AdminUserId}");
        Console.WriteLine($"Customer user id: {snapshot.CustomerUserId}");
        Console.WriteLine($"Manager user id: {snapshot.ManagerUserId}, manager id: {snapshot.ManagerId}");
        Console.WriteLine($"Courier user id: {snapshot.CourierUserId}, courier id: {snapshot.CourierId}");
        Console.WriteLine($"Store id: {snapshot.StoreId}, category id: {snapshot.CategoryId}");
        Console.WriteLine("Демо-аккаунты:");
        Console.WriteLine("  admin@supermarket.local / StrongPass1");
        Console.WriteLine("  customer@supermarket.local / StrongPass1");
        Console.WriteLine("  manager@supermarket.local / StrongPass1");
        Console.WriteLine("  courier@supermarket.local / StrongPass1");
    }

    private async Task RunProfileMenuAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Профиль",
                [
                    "1 - Показать профиль",
                    "2 - Изменить ФИО, email и телефон",
                    "3 - Изменить пароль",
                    "0 - Назад"
                ],
                0,
                3);

            switch (choice)
            {
                case 1:
                    await ShowActorProfileAsync(session, cancellationToken);
                    break;
                case 2:
                    session = await UpdateMyContactInfoAsync(session, cancellationToken);
                    break;
                case 3:
                    await ChangeMyPasswordAsync(session, cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task ShowActorProfileAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        switch (session.ActorRole)
        {
            case ApplicationActorRole.Manager:
                await ShowManagerProfileAsync(session, cancellationToken);
                break;
            case ApplicationActorRole.Courier:
                await ShowCourierProfileAsync(session, cancellationToken);
                break;
            default:
                await ShowUserProfileAsync(session, cancellationToken);
                break;
        }
    }

    private async Task<AuthenticatedSession> UpdateMyContactInfoAsync(
        AuthenticatedSession session,
        CancellationToken cancellationToken)
    {
        var fullName = ReadRequiredString("ФИО");
        var email = ReadRequiredString("Email");
        var phone = ReadOptionalString("Телефон");

        await _userService.UpdateContactInfoAsync(
            session.User.Id,
            fullName,
            email,
            phone,
            cancellationToken);

        Console.WriteLine("Контактные данные обновлены.");
        return await ReloadSessionAsync(session.User.Id, cancellationToken);
    }

    private async Task ChangeMyPasswordAsync(
        AuthenticatedSession session,
        CancellationToken cancellationToken)
    {
        var currentPassword = ReadRequiredString("Текущий пароль");
        var newPassword = ReadRequiredString("Новый пароль");
        await _userService.ChangePasswordAsync(
            session.User.Id,
            currentPassword,
            newPassword,
            cancellationToken);
        Console.WriteLine("Пароль обновлен.");
    }

    private async Task ShowUserProfileAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        Console.WriteLine($"Id: {session.User.Id}");
        Console.WriteLine($"ФИО: {session.User.FullName}");
        Console.WriteLine($"Email: {session.User.Email}");
        Console.WriteLine($"Логин: {session.User.Login}");
        Console.WriteLine($"Системная роль: {session.User.Role}");
        Console.WriteLine($"Актор UI: {session.ActorRole}");
        Console.WriteLine($"Телефон: {session.User.Phone ?? "-"}");
        Console.WriteLine($"Дата регистрации (UTC): {session.User.CreatedAtUtc:O}");

        var addressCount = (await _addressRepository.GetByUserIdAsync(session.User.Id, cancellationToken)).Count;
        Console.WriteLine($"Количество адресов: {addressCount}");
    }

    private async Task ShowManagerProfileAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        await ShowUserProfileAsync(session, cancellationToken);
        Console.WriteLine($"ManagerId: {session.ManagerProfile!.Id}");
        Console.WriteLine($"StoreId: {session.ManagerProfile.StoreId}");
        Console.WriteLine($"HiredAtUtc: {session.ManagerProfile.HiredAtUtc:O}");
    }

    private async Task ShowCourierProfileAsync(AuthenticatedSession session, CancellationToken cancellationToken)
    {
        await ShowUserProfileAsync(session, cancellationToken);
        Console.WriteLine($"CourierId: {session.CourierProfile!.Id}");
    }

    private async Task ShowCatalogAsync(CancellationToken cancellationToken)
    {
        var products = await _productService.GetProductsAsync(1, 200, cancellationToken);
        Console.WriteLine($"Товаров в каталоге: {products.Count}");

        foreach (var product in products)
        {
            Console.WriteLine(
                $"[{product.Id}] {product.Name} | categoryId={product.CategoryId} | цена={product.Price:F2} | скидка={product.Discount:F2}% | итог={product.EffectivePrice:F2}");
        }
    }

    private async Task SearchProductsAsync(CancellationToken cancellationToken)
    {
        var query = ReadRequiredString("Поисковый запрос");
        var limit = ReadInt("Лимит", 1);
        var products = await _productService.SearchProductsAsync(query, limit, cancellationToken);

        Console.WriteLine($"Найдено товаров: {products.Count}");
        foreach (var product in products)
        {
            Console.WriteLine($"[{product.Id}] {product.Name} | {product.EffectivePrice:F2} руб.");
        }
    }

    private async Task ShowProductsByCategoryAsync(CancellationToken cancellationToken)
    {
        await ShowCategoriesAsync(cancellationToken);
        var categoryId = ReadLong("Id категории", 1);
        var products = await _productService.GetProductsByCategoryAsync(categoryId, cancellationToken);

        Console.WriteLine($"Товаров в категории: {products.Count}");
        foreach (var product in products)
        {
            Console.WriteLine($"[{product.Id}] {product.Name} | {product.EffectivePrice:F2} руб.");
        }
    }

    private async Task ShowProductDetailsAsync(AuthenticatedSession? session, CancellationToken cancellationToken)
    {
        var productId = ReadLong("Id товара", 1);
        var details = await _reviewService.GetProductDetailsAsync(productId, cancellationToken);
        Console.WriteLine($"Товар: {details.Name}");
        Console.WriteLine($"Цена: {details.Price:F2}");
        Console.WriteLine($"Скидка: {details.Discount:F2}%");
        Console.WriteLine($"Итоговая цена: {details.FinalPrice:F2}");
        Console.WriteLine($"Средний рейтинг: {details.AverageRating:F2}");
        Console.WriteLine("Отзывы:");

        if (details.Reviews.Count == 0)
        {
            Console.WriteLine("  Отзывов пока нет.");
        }
        else
        {
            foreach (var review in details.Reviews)
            {
                Console.WriteLine(
                    $"  [{review.ReviewId}] userId={review.UserId} rating={review.Rating} created={review.CreatedAtUtc:O}");
                Console.WriteLine($"      {review.Text}");
            }
        }

        if (session is null)
        {
            return;
        }

        var choice = ReadMenuChoice(
            "Отзывы пользователя",
            [
                "1 - Добавить отзыв",
                "2 - Изменить мой отзыв",
                "3 - Удалить мой отзыв",
                "0 - Назад"
            ],
            0,
            3);

        switch (choice)
        {
            case 1:
                await CreateReviewAsync(session.User.Id, productId, cancellationToken);
                break;
            case 2:
                await UpdateReviewAsync(session.User.Id, productId, cancellationToken);
                break;
            case 3:
                await DeleteReviewAsync(session.User.Id, productId, cancellationToken);
                break;
        }
    }

    private async Task ShowCartAsync(long userId, CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetCartByUserIdAsync(userId, cancellationToken);
        Console.WriteLine($"Корзина пользователя {userId}. Позиций: {cart.Items.Count}");

        if (cart.Items.Count == 0)
        {
            Console.WriteLine("Корзина пуста.");
            return;
        }

        var products = await _productRepository.GetByIdsAsync(cart.Items.Select(x => x.ProductId).Distinct().ToArray(), cancellationToken);
        var productsById = products.ToDictionary(x => x.Id);

        foreach (var item in cart.Items)
        {
            var productName = productsById.TryGetValue(item.ProductId, out var product)
                ? product.Name
                : "<не найден>";

            Console.WriteLine($"[{item.ProductId}] {productName} | quantity={item.Quantity}");
        }
    }

    private async Task AddProductToCartAsync(long userId, CancellationToken cancellationToken)
    {
        var productId = ReadLong("Id товара", 1);
        var quantity = ReadDouble("Количество", 0.01);
        await _cartService.AddToCartAsync(userId, productId, quantity, cancellationToken);
        Console.WriteLine("Товар добавлен в корзину.");
    }

    private async Task UpdateCartItemAsync(long userId, CancellationToken cancellationToken)
    {
        var productId = ReadLong("Id товара", 1);
        var quantity = ReadDouble("Новое количество", 0.01);
        await _cartService.UpdateCartItemAsync(userId, productId, quantity, cancellationToken);
        Console.WriteLine("Количество обновлено.");
    }

    private async Task RemoveCartItemAsync(long userId, CancellationToken cancellationToken)
    {
        var productId = ReadLong("Id товара", 1);
        await _cartService.RemoveFromCartAsync(userId, productId, cancellationToken);
        Console.WriteLine("Товар удален из корзины.");
    }

    private async Task ShowAddressesAsync(long userId, CancellationToken cancellationToken)
    {
        var addresses = await _addressRepository.GetByUserIdAsync(userId, cancellationToken);
        Console.WriteLine($"Адресов: {addresses.Count}");

        foreach (var address in addresses)
        {
            Console.WriteLine($"[{address.Id}] {address.DisplayText}");
        }
    }

    private async Task AddAddressAsync(long userId, CancellationToken cancellationToken)
    {
        var address = new Address
        {
            UserId = userId,
            City = ReadRequiredString("Город"),
            Street = ReadRequiredString("Улица"),
            House = ReadRequiredString("Дом"),
            Apartment = ReadOptionalString("Квартира"),
            PostalCode = ReadRequiredString("Почтовый индекс")
        };

        var created = await _addressRepository.AddAsync(address, cancellationToken);
        Console.WriteLine($"Адрес добавлен: Id={created.Id}");
    }

    private async Task UpdateAddressAsync(long userId, CancellationToken cancellationToken)
    {
        await ShowAddressesAsync(userId, cancellationToken);
        var addressId = ReadLong("Id адреса", 1);
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException("Адрес не найден.");

        if (address.UserId != userId)
        {
            throw new ValidationException("Адрес не принадлежит пользователю.");
        }

        address.City = ReadRequiredString("Город");
        address.Street = ReadRequiredString("Улица");
        address.House = ReadRequiredString("Дом");
        address.Apartment = ReadOptionalString("Квартира");
        address.PostalCode = ReadRequiredString("Почтовый индекс");

        await _addressRepository.UpdateAsync(address, cancellationToken);
        Console.WriteLine("Адрес обновлен.");
    }

    private async Task DeleteAddressAsync(long userId, CancellationToken cancellationToken)
    {
        await ShowAddressesAsync(userId, cancellationToken);
        var addressId = ReadLong("Id адреса", 1);
        var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken)
            ?? throw new NotFoundException("Адрес не найден.");

        if (address.UserId != userId)
        {
            throw new ValidationException("Адрес не принадлежит пользователю.");
        }

        await _addressRepository.DeleteAsync(addressId, cancellationToken);
        Console.WriteLine("Адрес удален.");
    }

    private async Task ShowAvailableStoresAsync(long userId, CancellationToken cancellationToken)
    {
        var stores = await _orderService.GetAvailableStoresAsync(userId, cancellationToken);
        Console.WriteLine($"Доступно магазинов: {stores.Count}");

        foreach (var store in stores)
        {
            Console.WriteLine($"[{store.StoreId}] {store.Address} | ожидаемая сумма={store.EstimatedTotalCost:F2}");
        }
    }

    private async Task CreateOrderAsync(long userId, CancellationToken cancellationToken)
    {
        var availableStores = await _orderService.GetAvailableStoresAsync(userId, cancellationToken);
        if (availableStores.Count == 0)
        {
            Console.WriteLine("Нет доступных магазинов для текущей корзины.");
            return;
        }

        await ShowAvailableStoresAsync(userId, cancellationToken);
        await ShowAddressesAsync(userId, cancellationToken);

        var storeId = ReadLong("Id магазина", 1);
        var addressId = ReadLong("Id адреса", 1);
        var deliveryType = ReadMenuChoice(
            "Способ получения",
            [
                "1 - Самовывоз",
                "2 - Доставка курьером"
            ],
            1,
            2) == 1
            ? DeliveryType.Pickup
            : DeliveryType.Courier;

        var order = await _orderService.CreateOrderAsync(
            new CreateOrderRequest(userId, storeId, addressId, deliveryType),
            cancellationToken);

        Console.WriteLine($"Заказ создан: Id={order.OrderId}, статус={order.Status}, сумма={order.TotalCost:F2}");
    }

    private async Task ConfirmOrderAsync(long userId, CancellationToken cancellationToken)
    {
        await ShowUserOrdersAsync(userId, cancellationToken);
        var orderId = ReadLong("Id заказа для подтверждения", 1);
        var order = await _orderService.ConfirmOrderAsync(userId, orderId, cancellationToken);
        Console.WriteLine($"Заказ подтвержден. Новый статус: {order.Status}");
    }

    private async Task ShowUserOrdersAsync(long userId, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetOrdersByUserAsync(userId, cancellationToken);
        Console.WriteLine($"Заказов пользователя: {orders.Count}");

        foreach (var order in orders)
        {
            PrintOrder(order);
        }
    }

    private async Task ShowStoreOrdersAsync(long storeId, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetOrdersByStoreAsync(storeId, cancellationToken);
        Console.WriteLine($"Заказов магазина: {orders.Count}");

        var productIds = orders
            .SelectMany(x => x.Items)
            .Select(x => x.ProductId)
            .Distinct()
            .ToArray();
        var products = productIds.Length == 0
            ? Array.Empty<Product>()
            : await _productRepository.GetByIdsAsync(productIds, cancellationToken);
        var productsById = products.ToDictionary(x => x.Id);

        var categories = await _categoryRepository.GetCategoriesAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id);

        foreach (var order in orders)
        {
            PrintStoreOrder(order, productsById, categoriesById);
        }
    }

    private async Task UpdateOrderStatusAsync(long storeId, OrderStatus targetStatus, CancellationToken cancellationToken)
    {
        await ShowStoreOrdersAsync(storeId, cancellationToken);
        var orderId = ReadLong("Id заказа", 1);
        await _orderService.UpdateOrderStatusAsync(orderId, targetStatus, cancellationToken);
        Console.WriteLine($"Статус заказа изменен на {targetStatus}.");
    }

    private async Task CreateReviewAsync(long userId, long productId, CancellationToken cancellationToken)
    {
        var rating = ReadInt("Оценка (1-5)", 1, 5);
        var text = ReadRequiredString("Текст отзыва");
        var details = await _reviewService.CreateReviewAsync(
            userId,
            new CreateReviewRequest(productId, rating, text),
            cancellationToken);
        Console.WriteLine($"Отзыв создан. Новый средний рейтинг: {details.AverageRating:F2}");
    }

    private async Task UpdateReviewAsync(long userId, long productId, CancellationToken cancellationToken)
    {
        var review = await _reviewRepository.GetByUserAndProductAsync(userId, productId, cancellationToken)
            ?? throw new NotFoundException("У пользователя нет отзыва на этот товар.");

        review.Rating = ReadInt("Новая оценка (1-5)", 1, 5);
        review.Text = ReadRequiredString("Новый текст отзыва");
        await _reviewService.UpdateReviewAsync(review, cancellationToken);
        Console.WriteLine("Отзыв обновлен.");
    }

    private async Task DeleteReviewAsync(long userId, long productId, CancellationToken cancellationToken)
    {
        var review = await _reviewRepository.GetByUserAndProductAsync(userId, productId, cancellationToken)
            ?? throw new NotFoundException("У пользователя нет отзыва на этот товар.");

        await _reviewService.DeleteReviewAsync(review.Id, userId, cancellationToken);
        Console.WriteLine("Отзыв удален.");
    }

    private async Task DeleteReviewAsModeratorAsync(CancellationToken cancellationToken)
    {
        var productId = ReadLong("Id товара", 1);
        var details = await _reviewService.GetProductDetailsAsync(productId, cancellationToken);

        if (details.Reviews.Count == 0)
        {
            Console.WriteLine("У товара нет отзывов.");
            return;
        }

        foreach (var review in details.Reviews)
        {
            Console.WriteLine(
                $"[{review.ReviewId}] userId={review.UserId} rating={review.Rating} created={review.CreatedAtUtc:O}");
            Console.WriteLine($"    {review.Text}");
        }

        var reviewId = ReadLong("Id отзыва", 1);
        var reviewEntity = await _reviewRepository.GetByIdAsync(reviewId, cancellationToken)
            ?? throw new NotFoundException("Отзыв не найден.");

        await _reviewRepository.DeleteAsync(reviewEntity.Id, cancellationToken);
        Console.WriteLine("Отзыв удален модератором.");
    }

    private async Task CreateProductAsync(CancellationToken cancellationToken)
    {
        await ShowCategoriesAsync(cancellationToken);
        var product = new Product
        {
            CategoryId = ReadLong("Id категории", 1),
            Name = ReadRequiredString("Название товара"),
            Price = ReadDecimal("Цена", 0.01m),
            Units = ReadRequiredString("Единицы измерения"),
            Discount = ReadDecimal("Скидка (%)", 0m)
        };

        var created = await _productService.CreateProductAsync(product, cancellationToken);
        Console.WriteLine($"Товар создан: Id={created.Id}");
    }

    private async Task UpdateProductAsync(CancellationToken cancellationToken)
    {
        await ShowCatalogAsync(cancellationToken);
        var productId = ReadLong("Id товара", 1);
        var product = await _productService.GetProductByIdAsync(productId, cancellationToken);
        await ShowCategoriesAsync(cancellationToken);

        product.CategoryId = ReadLong("Id категории", 1);
        product.Name = ReadRequiredString("Название товара");
        product.Price = ReadDecimal("Цена", 0.01m);
        product.Units = ReadRequiredString("Единицы измерения");
        product.Discount = ReadDecimal("Скидка (%)", 0m);

        await _productService.UpdateProductAsync(product, cancellationToken);
        Console.WriteLine("Товар обновлен.");
    }

    private async Task DeleteProductAsync(CancellationToken cancellationToken)
    {
        await ShowCatalogAsync(cancellationToken);
        var productId = ReadLong("Id товара", 1);
        await _productService.DeleteProductAsync(productId, cancellationToken);
        Console.WriteLine("Товар удален.");
    }

    private async Task ShowStoreInventoryAsync(long storeId, CancellationToken cancellationToken)
    {
        var items = await _storeProductRepository.GetProductsByStoreAsync(storeId, cancellationToken);
        var products = await _productRepository.GetByIdsAsync(items.Select(x => x.ProductId).Distinct().ToArray(), cancellationToken);
        var productsById = products.ToDictionary(x => x.Id);

        Console.WriteLine($"Остатков: {items.Count}");
        foreach (var item in items.OrderBy(x => x.ProductId))
        {
            var name = productsById.TryGetValue(item.ProductId, out var product) ? product.Name : "<не найден>";
            Console.WriteLine($"store={item.StoreId} product={item.ProductId} ({name}) quantity={item.Quantity}");
        }
    }

    private async Task UpsertStoreInventoryAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowCatalogAsync(cancellationToken);
        var productId = ReadLong("Id товара", 1);
        var quantity = ReadDouble("Количество", 0);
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
            Console.WriteLine("Позиция добавлена в остатки.");
            return;
        }

        existing.Quantity = quantity;
        await _storeProductRepository.UpdateAsync(existing, cancellationToken);
        Console.WriteLine("Остаток обновлен.");
    }

    private async Task DeleteStoreInventoryAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowStoreInventoryAsync(storeId, cancellationToken);
        var productId = ReadLong("Id товара", 1);
        await _storeProductRepository.DeleteAsync(storeId, productId, cancellationToken);
        Console.WriteLine("Позиция удалена из остатков.");
    }

    private async Task ShowCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await _categoryRepository.GetCategoriesAsync(cancellationToken);
        Console.WriteLine($"Категорий: {categories.Count}");

        foreach (var category in categories)
        {
            Console.WriteLine($"[{category.Id}] {category.Name}");
        }
    }

    private async Task CreateCategoryAsync(CancellationToken cancellationToken)
    {
        var name = ReadRequiredString("Название категории");
        var category = await _categoryRepository.AddAsync(new Category { Name = name }, cancellationToken);
        Console.WriteLine($"Категория создана: Id={category.Id}");
    }

    private async Task UpdateCategoryAsync(CancellationToken cancellationToken)
    {
        await ShowCategoriesAsync(cancellationToken);
        var categoryId = ReadLong("Id категории", 1);
        var category = await _categoryRepository.GetByIdAsync(categoryId, cancellationToken)
            ?? throw new NotFoundException("Категория не найдена.");

        category.Name = ReadRequiredString("Новое название категории");
        await _categoryRepository.UpdateAsync(category, cancellationToken);
        Console.WriteLine("Категория обновлена.");
    }

    private async Task DeleteCategoryAsync(CancellationToken cancellationToken)
    {
        await ShowCategoriesAsync(cancellationToken);
        var categoryId = ReadLong("Id категории", 1);
        await _categoryRepository.DeleteAsync(categoryId, cancellationToken);
        Console.WriteLine("Категория удалена.");
    }

    private async Task ShowStoresAsync(CancellationToken cancellationToken)
    {
        var stores = await _storeService.GetStoresAsync(1, 200, cancellationToken);
        Console.WriteLine($"Магазинов: {stores.Count}");

        foreach (var store in stores)
        {
            Console.WriteLine($"[{store.Id}] {store.Address} | площадь={store.Area:F2} | телефон={store.PhoneNumber}");
        }
    }

    private async Task CreateStoreAsync(CancellationToken cancellationToken)
    {
        var store = new Store
        {
            Address = ReadRequiredString("Адрес магазина"),
            Area = ReadDecimal("Площадь", 0.01m),
            PhoneNumber = ReadRequiredString("Телефон")
        };

        var created = await _storeService.CreateStoreAsync(store, cancellationToken);
        Console.WriteLine($"Магазин создан: Id={created.Id}");
    }

    private async Task UpdateStoreAsync(CancellationToken cancellationToken)
    {
        await ShowStoresAsync(cancellationToken);
        var storeId = ReadLong("Id магазина", 1);
        var store = await _storeService.GetStoreByIdAsync(storeId, cancellationToken);

        store.Address = ReadRequiredString("Адрес магазина");
        store.Area = ReadDecimal("Площадь", 0.01m);
        store.PhoneNumber = ReadRequiredString("Телефон");

        await _storeService.UpdateStoreAsync(store, cancellationToken);
        Console.WriteLine("Магазин обновлен.");
    }

    private async Task DeleteStoreAsync(CancellationToken cancellationToken)
    {
        await ShowStoresAsync(cancellationToken);
        var storeId = ReadLong("Id магазина", 1);
        await _storeService.DeleteStoreAsync(storeId, cancellationToken);
        Console.WriteLine("Магазин удален.");
    }

    private async Task ShowUserByLoginAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя");
        var user = await _userRepository.GetByLoginAsync(login, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

        var manager = await _managerRepository.GetByUserIdAsync(user.Id, cancellationToken);
        var courier = await _courierRepository.GetByUserIdAsync(user.Id, cancellationToken);

        Console.WriteLine($"Id={user.Id} | {user.FullName} | role={user.Role}");
        Console.WriteLine($"Email={user.Email} | phone={user.Phone ?? "-"}");
        Console.WriteLine($"Manager profile: {(manager is null ? "нет" : $"managerId={manager.Id}, storeId={manager.StoreId}")}");
        Console.WriteLine($"Courier profile: {(courier is null ? "нет" : $"courierId={courier.Id}")}");
    }

    private async Task UpdateUserRoleAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя");
        var user = await _userRepository.GetByLoginAsync(login, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

        var choice = ReadMenuChoice(
            "Новая роль пользователя",
            [
                "1 - Клиент",
                "2 - Менеджер",
                "3 - Курьер",
                "4 - Администратор",
                "5 - Гость"
            ],
            1,
            5);

        switch (choice)
        {
            case 1:
                await ApplyCustomerRoleAsync(user, cancellationToken);
                break;
            case 2:
                await ApplyManagerRoleAsync(user, cancellationToken);
                break;
            case 3:
                await ApplyCourierRoleAsync(user, cancellationToken);
                break;
            case 4:
                await ApplyAdministratorRoleAsync(user, cancellationToken);
                break;
            case 5:
                await ApplyGuestRoleAsync(user, cancellationToken);
                break;
        }
    }

    private async Task UpsertManagerProfileAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя менеджера");
        var user = await _userRepository.GetByLoginAsync(login, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

        await ApplyManagerRoleAsync(user, cancellationToken);
    }

    private async Task UpsertCourierProfileAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя курьера");
        var user = await _userRepository.GetByLoginAsync(login, cancellationToken)
            ?? throw new NotFoundException("Пользователь не найден.");

        await ApplyCourierRoleAsync(user, cancellationToken);
    }

    private async Task ApplyCustomerRoleAsync(User user, CancellationToken cancellationToken)
    {
        await RemoveStaffProfilesAsync(user.Id, cancellationToken);
        var updated = await _userService.UpdateUserRoleAsync(user.Id, UserRole.User, cancellationToken);
        Console.WriteLine($"Пользователь переведен в роль клиента. Системная роль: {updated.Role}");
    }

    private async Task ApplyGuestRoleAsync(User user, CancellationToken cancellationToken)
    {
        await RemoveStaffProfilesAsync(user.Id, cancellationToken);
        var updated = await _userService.UpdateUserRoleAsync(user.Id, UserRole.Guest, cancellationToken);
        Console.WriteLine($"Пользователь переведен в роль гостя. Системная роль: {updated.Role}");
    }

    private async Task ApplyAdministratorRoleAsync(User user, CancellationToken cancellationToken)
    {
        await RemoveStaffProfilesAsync(user.Id, cancellationToken);
        var updated = await _userService.UpdateUserRoleAsync(user.Id, UserRole.Administrator, cancellationToken);
        Console.WriteLine($"Пользователь переведен в роль администратора. Системная роль: {updated.Role}");
    }

    private async Task ApplyManagerRoleAsync(User user, CancellationToken cancellationToken)
    {
        await ShowStoresAsync(cancellationToken);
        var storeId = ReadLong("Id магазина", 1);
        var existing = await _managerRepository.GetByUserIdAsync(user.Id, cancellationToken);
        var courier = await _courierRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (courier is not null)
        {
            await _courierRepository.DeleteAsync(courier.Id, cancellationToken);
        }

        if (user.Role != UserRole.Manager)
        {
            await _userService.UpdateUserRoleAsync(user.Id, UserRole.Manager, cancellationToken);
        }

        if (existing is null)
        {
            var created = await _managerService.CreateManagerAsync(
                new Manager
                {
                    UserId = user.Id,
                    StoreId = storeId
                },
                cancellationToken);
            Console.WriteLine($"Профиль менеджера создан: managerId={created.Id}");
            return;
        }

        existing.StoreId = storeId;
        await _managerService.UpdateManagerAsync(existing, cancellationToken);
        Console.WriteLine("Профиль менеджера обновлен.");
    }

    private async Task ApplyCourierRoleAsync(User user, CancellationToken cancellationToken)
    {
        var manager = await _managerRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (manager is not null)
        {
            await _managerRepository.DeleteAsync(manager.Id, cancellationToken);
        }

        if (user.Role != UserRole.User)
        {
            await _userService.UpdateUserRoleAsync(user.Id, UserRole.User, cancellationToken);
        }

        var existing = await _courierRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (existing is null)
        {
            var created = await _courierRepository.AddAsync(new Courier { UserId = user.Id }, cancellationToken);
            Console.WriteLine($"Профиль курьера создан: courierId={created.Id}");
            return;
        }

        existing.UserId = user.Id;
        await _courierRepository.UpdateAsync(existing, cancellationToken);
        Console.WriteLine("Профиль курьера подтвержден.");
    }

    private async Task RemoveStaffProfilesAsync(long userId, CancellationToken cancellationToken)
    {
        var manager = await _managerRepository.GetByUserIdAsync(userId, cancellationToken);
        if (manager is not null)
        {
            await _managerRepository.DeleteAsync(manager.Id, cancellationToken);
        }

        var courier = await _courierRepository.GetByUserIdAsync(userId, cancellationToken);
        if (courier is not null)
        {
            await _courierRepository.DeleteAsync(courier.Id, cancellationToken);
        }
    }

    private async Task ShowManagersByStoreAsync(CancellationToken cancellationToken)
    {
        await ShowStoresAsync(cancellationToken);
        var storeId = ReadLong("Id магазина", 1);
        var managers = await _managerService.GetManagersByStoreAsync(storeId, cancellationToken);
        Console.WriteLine($"Менеджеров магазина: {managers.Count}");

        foreach (var manager in managers)
        {
            Console.WriteLine($"managerId={manager.Id} | userId={manager.UserId} | hiredAt={manager.HiredAtUtc:O}");
        }
    }

    private async Task ShowCouriersAsync(CancellationToken cancellationToken)
    {
        var couriers = await _courierRepository.GetCouriersAsync(cancellationToken);
        Console.WriteLine($"Курьеров: {couriers.Count}");

        foreach (var courier in couriers)
        {
            Console.WriteLine($"courierId={courier.Id} | userId={courier.UserId}");
        }
    }

    private async Task ShowCourierAvailableOrdersAsync(CancellationToken cancellationToken)
    {
        var orders = await GetOrdersAcrossAllStoresAsync(cancellationToken);
        var availableOrders = orders
            .Where(x => x.DeliveryType == DeliveryType.Courier)
            .Where(x => x.Status is OrderStatus.Confirmed or OrderStatus.Preparing)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToArray();

        Console.WriteLine($"Доступных заказов для доставки: {availableOrders.Length}");
        await PrintDeliveryOrdersAsync(availableOrders, cancellationToken);
    }

    private async Task AssignOrderToCourierAsync(long courierId, CancellationToken cancellationToken)
    {
        await ShowCourierAvailableOrdersAsync(cancellationToken);
        var orderId = ReadLong("Id заказа", 1);
        var order = await _courierService.AssignCourierToOrderAsync(courierId, orderId, cancellationToken);
        Console.WriteLine($"Заказ назначен: courierId={order.CourierId}, статус={order.Status}");
    }

    private async Task ShowCourierActiveOrdersAsync(long courierId, CancellationToken cancellationToken)
    {
        var orders = await GetOrdersAcrossAllStoresAsync(cancellationToken);
        var activeOrders = orders
            .Where(x => x.DeliveryType == DeliveryType.Courier)
            .Where(x => x.CourierId == courierId && x.Status == OrderStatus.OutForDelivery)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToArray();

        Console.WriteLine($"Активных доставок: {activeOrders.Length}");
        await PrintDeliveryOrdersAsync(activeOrders, cancellationToken);
    }

    private async Task CompleteCourierOrderAsync(long courierId, CancellationToken cancellationToken)
    {
        await ShowCourierActiveOrdersAsync(courierId, cancellationToken);
        var orderId = ReadLong("Id заказа", 1);
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        if (order.CourierId != courierId)
        {
            throw new ValidationException("Курьер не назначен на этот заказ.");
        }

        await _courierService.UpdateDeliveryStatusAsync(orderId, OrderStatus.Delivered, cancellationToken);
        Console.WriteLine("Доставка завершена.");
    }

    private async Task ShowManagerDeliveryOrdersAsync(long storeId, CancellationToken cancellationToken)
    {
        var orders = await GetOrdersByStoreWithItemsAsync(storeId, cancellationToken);
        var deliveryOrders = orders
            .Where(x => x.DeliveryType == DeliveryType.Courier)
            .Where(x => x.Status is OrderStatus.Confirmed or OrderStatus.Preparing or OrderStatus.OutForDelivery)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToArray();

        Console.WriteLine($"Заказов магазина на доставку: {deliveryOrders.Length}");
        await PrintDeliveryOrdersAsync(deliveryOrders, cancellationToken);
    }

    private async Task AssignCourierToStoreOrderAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowManagerDeliveryOrdersAsync(storeId, cancellationToken);
        await ShowCouriersAsync(cancellationToken);

        var orderId = ReadLong("Id заказа", 1);
        var courierId = ReadLong("Id курьера", 1);
        var order = await LoadStoreOrderAsync(storeId, orderId, cancellationToken);

        if (order.DeliveryType != DeliveryType.Courier)
        {
            throw new ValidationException("Курьера можно назначить только на заказ с доставкой.");
        }

        if (order.Status is not OrderStatus.Confirmed and not OrderStatus.Preparing)
        {
            throw new ValidationException("Курьера можно назначить только на подтвержденный или собираемый заказ.");
        }

        var updated = await _courierService.AssignCourierToOrderAsync(courierId, orderId, cancellationToken);
        Console.WriteLine($"Курьер назначен. Статус заказа: {updated.Status}");
    }

    private async Task CompleteStoreDeliveryAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowManagerDeliveryOrdersAsync(storeId, cancellationToken);

        var orderId = ReadLong("Id заказа", 1);
        var order = await LoadStoreOrderAsync(storeId, orderId, cancellationToken);
        if (order.Status != OrderStatus.OutForDelivery)
        {
            throw new ValidationException("Завершить можно только заказ в статусе OutForDelivery.");
        }

        await _courierService.UpdateDeliveryStatusAsync(orderId, OrderStatus.Delivered, cancellationToken);
        Console.WriteLine("Доставка завершена менеджером.");
    }

    private async Task<Order> LoadStoreOrderAsync(
        long storeId,
        long orderId,
        CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Заказ не найден.");

        if (order.StoreId != storeId)
        {
            throw new ValidationException("Заказ не относится к магазину менеджера.");
        }

        order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        return order;
    }

    private async Task<IReadOnlyCollection<Order>> GetOrdersByStoreWithItemsAsync(
        long storeId,
        CancellationToken cancellationToken)
    {
        var orders = await _orderRepository.GetByStoreIdAsync(storeId, cancellationToken);
        foreach (var order in orders)
        {
            order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
        }

        return orders;
    }

    private async Task<IReadOnlyCollection<Order>> GetOrdersAcrossAllStoresAsync(CancellationToken cancellationToken)
    {
        var stores = await _storeRepository.GetAllAsync(cancellationToken);
        var orders = new List<Order>();

        foreach (var store in stores)
        {
            var storeOrders = await _orderRepository.GetByStoreIdAsync(store.Id, cancellationToken);
            foreach (var order in storeOrders)
            {
                order.Items = (await _orderItemRepository.GetByOrderIdAsync(order.Id, cancellationToken)).ToList();
            }

            orders.AddRange(storeOrders);
        }

        return orders;
    }

    private async Task PrintDeliveryOrdersAsync(
        IReadOnlyCollection<Order> orders,
        CancellationToken cancellationToken)
    {
        var storesById = (await _storeRepository.GetAllAsync(cancellationToken))
            .ToDictionary(x => x.Id);
        var addressesById = await LoadAddressesByIdAsync(orders.Select(x => x.AddressId), cancellationToken);

        foreach (var order in orders)
        {
            var storeAddress = storesById.TryGetValue(order.StoreId, out var store)
                ? store.Address
                : "<магазин не найден>";
            var customerAddress = addressesById.TryGetValue(order.AddressId, out var address)
                ? address.DisplayText
                : "<адрес не найден>";

            Console.WriteLine(
                $"[{order.Id}] status={order.Status} courier={order.CourierId?.ToString() ?? "-"} total={order.TotalCost:F2}");
            Console.WriteLine($"    Магазин: {storeAddress}");
            Console.WriteLine($"    Клиент: {customerAddress}");
        }
    }

    private async Task<Dictionary<long, Address>> LoadAddressesByIdAsync(
        IEnumerable<long> addressIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, Address>();

        foreach (var addressId in addressIds.Distinct())
        {
            var address = await _addressRepository.GetByIdAsync(addressId, cancellationToken);
            if (address is not null)
            {
                result[addressId] = address;
            }
        }

        return result;
    }

    private static void PrintOrder(OrderDto order)
    {
        Console.WriteLine(
            $"[{order.OrderId}] user={order.UserId} store={order.StoreId} address={order.AddressId} delivery={order.DeliveryType} status={order.Status} total={order.TotalCost:F2}");

        foreach (var item in order.Items)
        {
            Console.WriteLine(
                $"    product={item.ProductId} {item.ProductName} quantity={item.Quantity} total={item.TotalPrice:F2}");
        }
    }

    private static void PrintStoreOrder(
        OrderDto order,
        IReadOnlyDictionary<long, Product> productsById,
        IReadOnlyDictionary<long, Category> categoriesById)
    {
        Console.WriteLine(
            $"[{order.OrderId}] user={order.UserId} store={order.StoreId} address={order.AddressId} delivery={order.DeliveryType} status={order.Status} total={order.TotalCost:F2}");

        foreach (var item in order.Items)
        {
            productsById.TryGetValue(item.ProductId, out var product);
            var categoryName = product is not null && categoriesById.TryGetValue(product.CategoryId, out var category)
                ? category.Name
                : "-";
            var units = product?.Units ?? "-";

            Console.WriteLine(
                $"    product={item.ProductId} {item.ProductName} category={categoryName} units={units} quantity={item.Quantity} total={item.TotalPrice:F2}");
        }
    }

    private static int ReadMenuChoice(string title, IReadOnlyList<string> options, int min, int max)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        foreach (var option in options)
        {
            Console.WriteLine(option);
        }

        return ReadInt("Выберите пункт", min, max);
    }

    private static int ReadInt(string prompt, int minValue, int? maxValue = null)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = Console.ReadLine();
            if (int.TryParse(raw, out var value) &&
                value >= minValue &&
                (!maxValue.HasValue || value <= maxValue.Value))
            {
                return value;
            }

            Console.WriteLine("Введите корректное целое число.");
        }
    }

    private static long ReadLong(string prompt, long minValue)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = Console.ReadLine();
            if (long.TryParse(raw, out var value) && value >= minValue)
            {
                return value;
            }

            Console.WriteLine("Введите корректное целое число.");
        }
    }

    private static double ReadDouble(string prompt, double minValue)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = (Console.ReadLine() ?? string.Empty).Replace(',', '.');
            if (double.TryParse(raw, CultureInfo.InvariantCulture, out var value) && value >= minValue)
            {
                return value;
            }

            Console.WriteLine("Введите корректное число.");
        }
    }

    private static decimal ReadDecimal(string prompt, decimal minValue)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = (Console.ReadLine() ?? string.Empty).Replace(',', '.');
            if (decimal.TryParse(raw, CultureInfo.InvariantCulture, out var value) && value >= minValue)
            {
                return value;
            }

            Console.WriteLine("Введите корректное число.");
        }
    }

    private static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                return raw;
            }

            Console.WriteLine("Значение обязательно.");
        }
    }

    private static string? ReadOptionalString(string prompt)
    {
        Console.Write($"{prompt} (можно оставить пустым): ");
        var raw = Console.ReadLine()?.Trim();
        return string.IsNullOrWhiteSpace(raw) ? null : raw;
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Нажмите Enter для продолжения...");
        Console.ReadLine();
    }
}
