using System.Globalization;
using Microsoft.Extensions.Logging;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.Infrastructure.DataAccess.Services;

namespace Supermarket.TechnologicalUI;

public sealed class TechnologicalConsoleApp
{
    private AuthenticatedSession? _currentSession;
    private readonly IAddressService _addressService;
    private readonly IAuthService _authService;
    private readonly ICartService _cartService;
    private readonly ICategoryService _categoryService;
    private readonly ICourierService _courierService;
    private readonly IInventoryService _inventoryService;
    private readonly SupermarketDatabaseInitializer _databaseInitializer;
    private readonly IManagerService _managerService;
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;
    private readonly IPromotionService _promotionService;
    private readonly IReviewService _reviewService;
    private readonly IStaffService _staffService;
    private readonly IStoreService _storeService;
    private readonly IUserService _userService;
    private readonly ILogger<TechnologicalConsoleApp> _logger;

    public TechnologicalConsoleApp(
        IAddressService addressService,
        IAuthService authService,
        ICartService cartService,
        ICategoryService categoryService,
        ICourierService courierService,
        IInventoryService inventoryService,
        SupermarketDatabaseInitializer databaseInitializer,
        IManagerService managerService,
        IOrderService orderService,
        IProductService productService,
        IPromotionService promotionService,
        IReviewService reviewService,
        IStaffService staffService,
        IStoreService storeService,
        IUserService userService,
        ILogger<TechnologicalConsoleApp> logger)
    {
        _addressService = addressService;
        _authService = authService;
        _cartService = cartService;
        _categoryService = categoryService;
        _courierService = courierService;
        _inventoryService = inventoryService;
        _databaseInitializer = databaseInitializer;
        _managerService = managerService;
        _orderService = orderService;
        _productService = productService;
        _promotionService = promotionService;
        _reviewService = reviewService;
        _staffService = staffService;
        _storeService = storeService;
        _userService = userService;
        _logger = logger;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        await _databaseInitializer.InitializeAsync(cancellationToken);
        _logger.LogInformation("Technological UI started.");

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
                        "0 - Выход"
                    ],
                    0,
                    5);

                switch (choice)
                {
                    case 1:
                        await RegisterAsync(cancellationToken);
                        break;
                    case 2:
                    {
                        var session = await LoginAsync(cancellationToken);
                        await RunAuthenticatedMenuAsync(session, cancellationToken);
                        _currentSession = null;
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
                    case 0:
                        return 0;
                }
            }
            catch (DomainException exception)
            {
                _logger.LogWarning(exception, "Handled domain exception. Actor={Actor}", DescribeActor(_currentSession));
                Console.WriteLine($"Ошибка домена: {exception.Message}");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unhandled exception. Actor={Actor}", DescribeActor(_currentSession));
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
                _currentSession = session;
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
                _logger.LogWarning(
                    exception,
                    "Handled domain exception in authenticated menu. Actor={Actor}",
                    DescribeActor(session));
                Console.WriteLine($"Ошибка домена: {exception.Message}");
                Pause();
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Unhandled exception in authenticated menu. Actor={Actor}",
                    DescribeActor(session));
                Console.WriteLine($"Ошибка: {exception.Message}");
                Pause();
            }

            session = await ReloadSessionAsync(session.User.Id, cancellationToken);
            _currentSession = session;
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
                "8 - Покупки как пользователь",
                "0 - Выйти из аккаунта"
            ],
            0,
            8);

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
                    "5 - Акции",
                    "0 - Назад"
                ],
                0,
                5);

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
                case 5:
                    await RunPromotionsMenuAsync(cancellationToken);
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
        _logger.LogInformation(
            "User registered successfully. UserId={UserId}; Email={Email}; Login={Login}",
            user.Id,
            user.Email,
            user.Login);
    }

    private async Task<AuthenticatedSession> LoginAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Вход в систему");
        var email = ReadRequiredString("Email");
        var password = ReadRequiredString("Пароль");

        var userDto = await _authService.LoginAsync(new LoginRequest(email, password), cancellationToken);
        var session = await ReloadSessionAsync(userDto.Id, cancellationToken);
        Console.WriteLine($"Успешный вход: {session.User.FullName}. Актор: {session.ActorRole}.");
        _logger.LogInformation(
            "User logged in successfully. UserId={UserId}; Email={Email}; Role={Role}",
            session.User.Id,
            session.User.Email,
            session.ActorRole);
        return session;
    }

    private async Task<AuthenticatedSession> ReloadSessionAsync(long userId, CancellationToken cancellationToken)
    {
        var state = await _staffService.GetUserActorStateByIdAsync(userId, cancellationToken);
        return ToSession(state);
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

    private static AuthenticatedSession ToSession(UserActorState state) =>
        new(
            state.User,
            ResolveActorRole(state.User, state.ManagerProfile, state.CourierProfile),
            state.ManagerProfile,
            state.CourierProfile);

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

        var addressCount = (await _addressService.GetAddressesByUserIdAsync(session.User.Id, cancellationToken)).Count;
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
                $"[{product.Id}] {product.Name} | categoryId={product.CategoryId} | цена={product.Price:F2} | скидка={product.Discount:F2}% | итог={product.EffectivePrice:F2} | акции={FormatPromotions(product.Promotions)}");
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
            Console.WriteLine($"[{product.Id}] {product.Name} | {product.EffectivePrice:F2} руб. | акции={FormatPromotions(product.Promotions)}");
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
            Console.WriteLine($"[{product.Id}] {product.Name} | {product.EffectivePrice:F2} руб. | акции={FormatPromotions(product.Promotions)}");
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
        Console.WriteLine($"Акции: {FormatPromotions(details.Promotions)}");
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

        var products = await _productService.GetProductsByIdsAsync(cart.Items.Select(x => x.ProductId).Distinct().ToArray(), cancellationToken);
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
        var addresses = await _addressService.GetAddressesByUserIdAsync(userId, cancellationToken);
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

        var created = await _addressService.CreateAddressAsync(address, cancellationToken);
        Console.WriteLine($"Адрес добавлен: Id={created.Id}");
    }

    private async Task UpdateAddressAsync(long userId, CancellationToken cancellationToken)
    {
        await ShowAddressesAsync(userId, cancellationToken);
        var addressId = ReadLong("Id адреса", 1);
        var address = await _addressService.GetAddressByIdAsync(addressId, cancellationToken);

        address.City = ReadRequiredString("Город");
        address.Street = ReadRequiredString("Улица");
        address.House = ReadRequiredString("Дом");
        address.Apartment = ReadOptionalString("Квартира");
        address.PostalCode = ReadRequiredString("Почтовый индекс");

        await _addressService.UpdateAddressAsync(userId, address, cancellationToken);
        Console.WriteLine("Адрес обновлен.");
    }

    private async Task DeleteAddressAsync(long userId, CancellationToken cancellationToken)
    {
        await ShowAddressesAsync(userId, cancellationToken);
        var addressId = ReadLong("Id адреса", 1);
        await _addressService.DeleteAddressAsync(userId, addressId, cancellationToken);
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
        _logger.LogInformation(
            "Order created. Actor={Actor}; OrderId={OrderId}; StoreId={StoreId}; DeliveryType={DeliveryType}; TotalCost={TotalCost}",
            DescribeActor(_currentSession),
            order.OrderId,
            order.StoreId,
            order.DeliveryType,
            order.TotalCost);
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
            : await _productService.GetProductsByIdsAsync(productIds, cancellationToken);
        var productsById = products.ToDictionary(x => x.Id);

        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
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
        await _reviewService.UpdateOwnReviewAsync(
            userId,
            new CreateReviewRequest(
                productId,
                ReadInt("Новая оценка (1-5)", 1, 5),
                ReadRequiredString("Новый текст отзыва")),
            cancellationToken);
        Console.WriteLine("Отзыв обновлен.");
    }

    private async Task DeleteReviewAsync(long userId, long productId, CancellationToken cancellationToken)
    {
        await _reviewService.DeleteOwnReviewAsync(userId, productId, cancellationToken);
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
        await _reviewService.DeleteReviewAsModeratorAsync(reviewId, cancellationToken);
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

    private async Task RunPromotionsMenuAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var choice = ReadMenuChoice(
                "Управление акциями",
                [
                    "1 - Показать акции",
                    "2 - Создать акцию",
                    "3 - Изменить акцию",
                    "4 - Удалить акцию",
                    "0 - Назад"
                ],
                0,
                4);

            switch (choice)
            {
                case 1:
                    await ShowPromotionsAsync(cancellationToken);
                    break;
                case 2:
                    await CreatePromotionAsync(cancellationToken);
                    break;
                case 3:
                    await UpdatePromotionAsync(cancellationToken);
                    break;
                case 4:
                    await DeletePromotionAsync(cancellationToken);
                    break;
                case 0:
                    return;
            }

            Pause();
        }
    }

    private async Task ShowPromotionsAsync(CancellationToken cancellationToken)
    {
        var promotions = await _promotionService.GetPromotionsAsync(cancellationToken);
        Console.WriteLine($"Акций: {promotions.Count}");

        foreach (var promotion in promotions)
        {
            var productIds = (await _promotionService.GetPromotionProductsAsync(promotion.Id, cancellationToken))
                .Select(x => x.Id)
                .OrderBy(x => x)
                .ToArray();

            Console.WriteLine(
                $"[{promotion.Id}] {promotion.Name} | badge={promotion.BadgeText} | период={promotion.StartsAtUtc:O}..{promotion.EndsAtUtc:O} | товары={string.Join(", ", productIds)}");
            Console.WriteLine($"    {promotion.Description}");
        }
    }

    private async Task CreatePromotionAsync(CancellationToken cancellationToken)
    {
        await ShowCatalogAsync(cancellationToken);
        var promotion = new Promotion
        {
            Name = ReadRequiredString("Название акции"),
            Description = ReadRequiredString("Описание"),
            BadgeText = ReadRequiredString("Текст бейджа"),
            StartsAtUtc = ReadDateTimeUtc("Начало акции UTC (например 2026-05-13 10:00)"),
            EndsAtUtc = ReadDateTimeUtc("Окончание акции UTC (например 2026-05-20 23:59)")
        };
        var productIds = ReadLongList("Id товаров через запятую");

        var created = await _promotionService.CreatePromotionAsync(promotion, productIds, cancellationToken);
        Console.WriteLine($"Акция создана: Id={created.Id}");
    }

    private async Task UpdatePromotionAsync(CancellationToken cancellationToken)
    {
        await ShowPromotionsAsync(cancellationToken);
        var promotionId = ReadLong("Id акции", 1);
        var promotion = await _promotionService.GetPromotionByIdAsync(promotionId, cancellationToken);
        var products = await _promotionService.GetPromotionProductsAsync(promotionId, cancellationToken);

        promotion.Name = ReadRequiredString("Название акции");
        promotion.Description = ReadRequiredString("Описание");
        promotion.BadgeText = ReadRequiredString("Текст бейджа");
        promotion.StartsAtUtc = ReadDateTimeUtc("Начало акции UTC");
        promotion.EndsAtUtc = ReadDateTimeUtc("Окончание акции UTC");

        Console.WriteLine($"Текущие товары акции: {string.Join(", ", products.Select(x => x.Id).OrderBy(x => x))}");
        var productIds = ReadLongList("Новый список Id товаров через запятую");

        await _promotionService.UpdatePromotionAsync(promotion, productIds, cancellationToken);
        Console.WriteLine("Акция обновлена.");
    }

    private async Task DeletePromotionAsync(CancellationToken cancellationToken)
    {
        await ShowPromotionsAsync(cancellationToken);
        var promotionId = ReadLong("Id акции", 1);
        await _promotionService.DeletePromotionAsync(promotionId, cancellationToken);
        Console.WriteLine("Акция удалена.");
    }

    private async Task ShowStoreInventoryAsync(long storeId, CancellationToken cancellationToken)
    {
        var items = await _inventoryService.GetStoreInventoryAsync(storeId, cancellationToken);
        var products = await _productService.GetProductsByIdsAsync(items.Select(x => x.ProductId).Distinct().ToArray(), cancellationToken);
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
        var item = await _inventoryService.UpsertInventoryItemAsync(storeId, productId, quantity, cancellationToken);
        Console.WriteLine($"Остаток сохранен: productId={item.ProductId}, quantity={item.Quantity}");
    }

    private async Task DeleteStoreInventoryAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowStoreInventoryAsync(storeId, cancellationToken);
        var productId = ReadLong("Id товара", 1);
        await _inventoryService.DeleteInventoryItemAsync(storeId, productId, cancellationToken);
        Console.WriteLine("Позиция удалена из остатков.");
    }

    private async Task ShowCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        Console.WriteLine($"Категорий: {categories.Count}");

        foreach (var category in categories)
        {
            Console.WriteLine($"[{category.Id}] {category.Name}");
        }
    }

    private async Task CreateCategoryAsync(CancellationToken cancellationToken)
    {
        var name = ReadRequiredString("Название категории");
        var category = await _categoryService.CreateCategoryAsync(name, cancellationToken);
        Console.WriteLine($"Категория создана: Id={category.Id}");
    }

    private async Task UpdateCategoryAsync(CancellationToken cancellationToken)
    {
        await ShowCategoriesAsync(cancellationToken);
        var categoryId = ReadLong("Id категории", 1);
        await _categoryService.UpdateCategoryAsync(
            categoryId,
            ReadRequiredString("Новое название категории"),
            cancellationToken);
        Console.WriteLine("Категория обновлена.");
    }

    private async Task DeleteCategoryAsync(CancellationToken cancellationToken)
    {
        await ShowCategoriesAsync(cancellationToken);
        var categoryId = ReadLong("Id категории", 1);
        await _categoryService.DeleteCategoryAsync(categoryId, cancellationToken);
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
        var user = await _staffService.GetUserProfileByLoginAsync(login, cancellationToken);

        Console.WriteLine($"Id={user.UserId} | {user.FullName} | role={user.ActorRole}");
        Console.WriteLine($"Email={user.Email} | phone={user.Phone ?? "-"}");
        Console.WriteLine($"System role={user.Role}");
        Console.WriteLine($"Manager profile: {(user.ManagerId is null ? "нет" : $"managerId={user.ManagerId}, storeId={user.ManagerStoreId}")}");
        Console.WriteLine($"Courier profile: {(user.CourierId is null ? "нет" : $"courierId={user.CourierId}")}");
    }

    private async Task UpdateUserRoleAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя");
        var user = await _staffService.GetUserProfileByLoginAsync(login, cancellationToken);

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
                await ApplyCustomerRoleAsync(user.UserId, cancellationToken);
                _logger.LogInformation("User role updated to Customer. Actor={Actor}; TargetUserId={UserId}", DescribeActor(_currentSession), user.UserId);
                break;
            case 2:
                await ApplyManagerRoleAsync(user.UserId, cancellationToken);
                _logger.LogInformation("User role updated to Manager. Actor={Actor}; TargetUserId={UserId}", DescribeActor(_currentSession), user.UserId);
                break;
            case 3:
                await ApplyCourierRoleAsync(user.UserId, cancellationToken);
                _logger.LogInformation("User role updated to Courier. Actor={Actor}; TargetUserId={UserId}", DescribeActor(_currentSession), user.UserId);
                break;
            case 4:
                await ApplyAdministratorRoleAsync(user.UserId, cancellationToken);
                _logger.LogInformation("User role updated to Administrator. Actor={Actor}; TargetUserId={UserId}", DescribeActor(_currentSession), user.UserId);
                break;
            case 5:
                await ApplyGuestRoleAsync(user.UserId, cancellationToken);
                _logger.LogInformation("User role updated to Guest. Actor={Actor}; TargetUserId={UserId}", DescribeActor(_currentSession), user.UserId);
                break;
        }
    }

    private async Task UpsertManagerProfileAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя менеджера");
        var user = await _staffService.GetUserProfileByLoginAsync(login, cancellationToken);

        await ApplyManagerRoleAsync(user.UserId, cancellationToken);
    }

    private async Task UpsertCourierProfileAsync(CancellationToken cancellationToken)
    {
        var login = ReadRequiredString("Логин пользователя курьера");
        var user = await _staffService.GetUserProfileByLoginAsync(login, cancellationToken);

        await ApplyCourierRoleAsync(user.UserId, cancellationToken);
    }

    private async Task ApplyCustomerRoleAsync(long userId, CancellationToken cancellationToken)
    {
        await _staffService.SetCustomerRoleAsync(userId, cancellationToken);
        Console.WriteLine("Пользователь переведен в роль клиента.");
    }

    private async Task ApplyGuestRoleAsync(long userId, CancellationToken cancellationToken)
    {
        await _staffService.SetGuestRoleAsync(userId, cancellationToken);
        Console.WriteLine("Пользователь переведен в роль гостя.");
    }

    private async Task ApplyAdministratorRoleAsync(long userId, CancellationToken cancellationToken)
    {
        await _staffService.SetAdministratorRoleAsync(userId, cancellationToken);
        Console.WriteLine("Пользователь переведен в роль администратора.");
    }

    private async Task ApplyManagerRoleAsync(long userId, CancellationToken cancellationToken)
    {
        await ShowStoresAsync(cancellationToken);
        var storeId = ReadLong("Id магазина", 1);
        var manager = await _staffService.SetManagerRoleAsync(userId, storeId, cancellationToken);
        Console.WriteLine($"Профиль менеджера сохранен: managerId={manager.Id}, storeId={manager.StoreId}");
    }

    private async Task ApplyCourierRoleAsync(long userId, CancellationToken cancellationToken)
    {
        var courier = await _staffService.SetCourierRoleAsync(userId, cancellationToken);
        Console.WriteLine($"Профиль курьера сохранен: courierId={courier.Id}");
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
        var couriers = await _staffService.GetCouriersAsync(cancellationToken);
        Console.WriteLine($"Курьеров: {couriers.Count}");

        foreach (var courier in couriers)
        {
            Console.WriteLine($"courierId={courier.Id} | userId={courier.UserId}");
        }
    }

    private async Task ShowCourierAvailableOrdersAsync(CancellationToken cancellationToken)
    {
        var availableOrders = await _courierService.GetAvailableDeliveryOrdersAsync(cancellationToken);

        Console.WriteLine($"Доступных заказов для доставки: {availableOrders.Count}");
        PrintDeliveryOrders(availableOrders);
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
        var activeOrders = await _courierService.GetActiveDeliveryOrdersAsync(courierId, cancellationToken);

        Console.WriteLine($"Активных доставок: {activeOrders.Count}");
        PrintDeliveryOrders(activeOrders);
    }

    private async Task CompleteCourierOrderAsync(long courierId, CancellationToken cancellationToken)
    {
        await ShowCourierActiveOrdersAsync(courierId, cancellationToken);
        var orderId = ReadLong("Id заказа", 1);
        await _courierService.CompleteOwnDeliveryAsync(courierId, orderId, cancellationToken);
        Console.WriteLine("Доставка завершена.");
    }

    private async Task ShowManagerDeliveryOrdersAsync(long storeId, CancellationToken cancellationToken)
    {
        var deliveryOrders = await _managerService.GetStoreDeliveryOrdersAsync(storeId, cancellationToken);

        Console.WriteLine($"Заказов магазина на доставку: {deliveryOrders.Count}");
        PrintDeliveryOrders(deliveryOrders);
    }

    private async Task AssignCourierToStoreOrderAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowManagerDeliveryOrdersAsync(storeId, cancellationToken);
        await ShowCouriersAsync(cancellationToken);

        var orderId = ReadLong("Id заказа", 1);
        var courierId = ReadLong("Id курьера", 1);
        var updated = await _managerService.AssignCourierToStoreOrderAsync(storeId, courierId, orderId, cancellationToken);
        Console.WriteLine($"Курьер назначен. Статус заказа: {updated.Status}");
    }

    private async Task CompleteStoreDeliveryAsync(long storeId, CancellationToken cancellationToken)
    {
        await ShowManagerDeliveryOrdersAsync(storeId, cancellationToken);

        var orderId = ReadLong("Id заказа", 1);
        await _managerService.CompleteStoreDeliveryAsync(storeId, orderId, cancellationToken);
        Console.WriteLine("Доставка завершена менеджером.");
    }

    private static void PrintDeliveryOrders(IReadOnlyCollection<DeliveryOrderDto> orders)
    {
        foreach (var order in orders)
        {
            Console.WriteLine(
                $"[{order.OrderId}] status={order.Status} courier={order.CourierId?.ToString() ?? "-"} total={order.TotalCost:F2}");
            Console.WriteLine($"    Магазин: {order.StoreAddress}");
            Console.WriteLine($"    Клиент: {order.CustomerAddress}");
        }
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

    private int ReadMenuChoice(string title, IReadOnlyList<string> options, int min, int max)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        foreach (var option in options)
        {
            Console.WriteLine(option);
        }

        var choice = ReadInt("Выберите пункт", min, max);
        var selectedOption = choice == 0
            ? "0 - Назад/Выход"
            : options.FirstOrDefault(x => x.StartsWith($"{choice} -", StringComparison.Ordinal))
                ?? choice.ToString(CultureInfo.InvariantCulture);

        _logger.LogInformation(
            "Menu option selected. Actor={Actor}; Menu={Menu}; Choice={Choice}; Option={Option}",
            DescribeActor(_currentSession),
            title,
            choice,
            selectedOption);

        return choice;
    }

    private static string DescribeActor(AuthenticatedSession? session) =>
        session is null
            ? "Anonymous"
            : $"UserId={session.User.Id}; Role={session.ActorRole}; Login={session.User.Login}";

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

    private static DateTime ReadDateTimeUtc(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(raw) &&
                DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var value))
            {
                return value;
            }

            Console.WriteLine("Введите корректную дату и время в UTC.");
        }
    }

    private static IReadOnlyCollection<long> ReadLongList(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var raw = Console.ReadLine()?.Trim() ?? string.Empty;
            var values = raw
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(value => long.TryParse(value, out var parsed) ? parsed : 0L)
                .Where(value => value > 0)
                .Distinct()
                .ToArray();

            if (values.Length > 0)
            {
                return values;
            }

            Console.WriteLine("Введите хотя бы один корректный Id товара.");
        }
    }

    private static string FormatPromotions<TPromotion>(IReadOnlyCollection<TPromotion> promotions)
    {
        if (promotions.Count == 0)
        {
            return "-";
        }

        return string.Join(", ", promotions.Select(static promotion =>
        {
            return promotion switch
            {
                Promotion entity => entity.BadgeText,
                ProductPromotionDto dto => dto.BadgeText,
                _ => promotion?.ToString() ?? string.Empty
            };
        }));
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Нажмите Enter для продолжения...");
        Console.ReadLine();
    }
}
