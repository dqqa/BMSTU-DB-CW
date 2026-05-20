using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;
using Supermarket.WebUI.Formatting;
using Supermarket.WebUI.Models.Deliveries;
using Supermarket.WebUI.Models.Management;

namespace Supermarket.WebUI.Controllers;

public sealed class ManagerController : ActorAwareControllerBase
{
    private readonly IAddressService _addressService;
    private readonly ICategoryService _categoryService;
    private readonly IInventoryService _inventoryService;
    private readonly ILogger<ManagerController> _logger;
    private readonly IManagerService _managerService;
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;
    private readonly IStoreService _storeService;
    private readonly IStaffService _staffService;
    private readonly IUserService _userService;

    public ManagerController(
        IAddressService addressService,
        ICategoryService categoryService,
        IInventoryService inventoryService,
        ILogger<ManagerController> logger,
        IManagerService managerService,
        IOrderService orderService,
        IProductService productService,
        IStoreService storeService,
        IStaffService staffService,
        IUserService userService)
        : base(staffService)
    {
        _addressService = addressService;
        _categoryService = categoryService;
        _inventoryService = inventoryService;
        _logger = logger;
        _managerService = managerService;
        _orderService = orderService;
        _productService = productService;
        _storeService = storeService;
        _staffService = staffService;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        var manager = await GetRequiredManagerProfileAsync(cancellationToken);
        var store = await _storeService.GetStoreByIdAsync(manager.StoreId, cancellationToken);
        ViewData["StoreAddress"] = store.Address;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        var manager = await GetRequiredManagerProfileAsync(cancellationToken);
        return View(await BuildOrdersPageAsync(manager.StoreId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartPreparing(long orderId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        try
        {
            var manager = await GetRequiredManagerProfileAsync(cancellationToken);
            await EnsureOrderBelongsToStoreAsync(manager.StoreId, orderId, cancellationToken);
            await _orderService.UpdateOrderStatusAsync(orderId, OrderStatus.Preparing, cancellationToken);
            TempData["SuccessMessage"] = $"Заказ #{orderId} переведен в статус «Сборка».";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Manager start preparing failed. OrderId={OrderId}", orderId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompletePickup(long orderId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        try
        {
            var manager = await GetRequiredManagerProfileAsync(cancellationToken);
            await EnsureOrderBelongsToStoreAsync(manager.StoreId, orderId, cancellationToken);
            await _orderService.UpdateOrderStatusAsync(orderId, OrderStatus.Delivered, cancellationToken);
            TempData["SuccessMessage"] = $"Заказ #{orderId} выдан клиенту.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Manager complete pickup failed. OrderId={OrderId}", orderId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Orders));
    }

    [HttpGet]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        var manager = await GetRequiredManagerProfileAsync(cancellationToken);
        return View(await BuildInventoryPageAsync(manager.StoreId, new InventoryEditViewModel(), cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInventory(
        [Bind(Prefix = "EditForm")] InventoryEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        var manager = await GetRequiredManagerProfileAsync(cancellationToken);

        if (!ModelState.IsValid)
        {
            return View("Inventory", await BuildInventoryPageAsync(manager.StoreId, model, cancellationToken));
        }

        try
        {
            var product = await _productService.GetProductByIdAsync(model.ProductId, cancellationToken);
            if (!DisplayFormats.AllowsFractionalQuantity(product.Units) && Math.Abs(model.Quantity - Math.Round(model.Quantity)) > 0.000001d)
            {
                throw new ValidationException("Для товаров в штуках количество должно быть целым.");
            }

            await _inventoryService.UpsertInventoryItemAsync(manager.StoreId, model.ProductId, model.Quantity, cancellationToken);
            TempData["SuccessMessage"] = "Остаток обновлён.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Inventory save failed. StoreId={StoreId}; ProductId={ProductId}", manager.StoreId, model.ProductId);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Inventory", await BuildInventoryPageAsync(manager.StoreId, model, cancellationToken));
        }

        return RedirectToAction(nameof(Inventory));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteInventory(long productId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        try
        {
            var manager = await GetRequiredManagerProfileAsync(cancellationToken);
            await _inventoryService.DeleteInventoryItemAsync(manager.StoreId, productId, cancellationToken);
            TempData["SuccessMessage"] = "Позиция остатка удалена.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Inventory delete failed. ProductId={ProductId}", productId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Inventory));
    }

    [HttpGet]
    public async Task<IActionResult> Deliveries(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        var manager = await GetRequiredManagerProfileAsync(cancellationToken);
        return View(await BuildDeliveriesPageAsync(manager.StoreId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignCourier(long orderId, long courierId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        try
        {
            var manager = await GetRequiredManagerProfileAsync(cancellationToken);
            await _managerService.AssignCourierToStoreOrderAsync(manager.StoreId, courierId, orderId, cancellationToken);
            TempData["SuccessMessage"] = $"Курьер #{courierId} назначен на заказ #{orderId}.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Courier assign failed. OrderId={OrderId}; CourierId={CourierId}", orderId, courierId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Deliveries));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteDelivery(long orderId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        try
        {
            var manager = await GetRequiredManagerProfileAsync(cancellationToken);
            await _managerService.CompleteStoreDeliveryAsync(manager.StoreId, orderId, cancellationToken);
            TempData["SuccessMessage"] = $"Доставка заказа #{orderId} завершена.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Manager delivery complete failed. OrderId={OrderId}", orderId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Deliveries));
    }

    [HttpGet]
    public async Task<IActionResult> SearchProducts(string query, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Manager))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return Json(Array.Empty<object>());
        }

        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id, x => x.Name);
        var products = await _productService.SearchProductsAsync(query.Trim(), 20, cancellationToken);

        return Json(products.Select(x => new
        {
            id = x.Id,
            name = x.Name,
            units = DisplayFormats.NormalizeUnit(x.Units),
            displayText = $"{x.Name} ({(categoriesById.TryGetValue(x.CategoryId, out var categoryName) ? categoryName : "Без категории")}, {DisplayFormats.NormalizeUnit(x.Units)})"
        }));
    }

    private async Task<ManagerOrdersPageViewModel> BuildOrdersPageAsync(long storeId, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetOrdersByStoreAsync(storeId, cancellationToken);
        var store = await _storeService.GetStoreByIdAsync(storeId, cancellationToken);
        var productIds = orders.SelectMany(x => x.Items).Select(x => x.ProductId).Distinct().ToArray();
        var addressIds = orders.Select(x => x.AddressId).Distinct().ToArray();
        var userIds = orders.Select(x => x.UserId).Distinct().ToArray();
        var products = productIds.Length == 0
            ? Array.Empty<Product>()
            : await _productService.GetProductsByIdsAsync(productIds, cancellationToken);
        List<Address> addresses = new();
        foreach (var addressId in addressIds)
        {
            var address = await _addressService.GetAddressByIdAsync(addressId, cancellationToken);
            addresses.Add(address);
        }
        var productsById = products.ToDictionary(x => x.Id);
        var addressesById = addresses.ToDictionary(x => x.Id);
        var usersById = await LoadExistingUsersByIdAsync(userIds, cancellationToken);

        return new ManagerOrdersPageViewModel
        {
            StoreAddress = store.Address,
            Orders = orders
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new StoreOrderViewModel
                {
                    OrderId = x.OrderId,
                    UserDisplayName = usersById.TryGetValue(x.UserId, out var user)
                        ? $"{user.FullName} ({user.Login})"
                        : $"Пользователь #{x.UserId}",
                    AddressText = addressesById.TryGetValue(x.AddressId, out var address)
                        ? address.DisplayText
                        : $"Адрес #{x.AddressId}",
                    DeliveryType = x.DeliveryType.ToString(),
                    Status = x.Status.ToString(),
                    CreatedAtUtc = x.CreatedAtUtc,
                    PayBeforeUtc = x.PayBeforeUtc,
                    TotalCost = x.Items.Sum(item => item.TotalPrice),
                    Items = x.Items.Select(item => new StoreOrderItemViewModel
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Units = productsById.TryGetValue(item.ProductId, out var product) ? product.Units : string.Empty,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Discount = item.Discount,
                        TotalPrice = item.TotalPrice
                    }).ToArray()
                })
                .ToArray()
        };
    }

    private async Task<ManagerInventoryPageViewModel> BuildInventoryPageAsync(
        long storeId,
        InventoryEditViewModel editForm,
        CancellationToken cancellationToken)
    {
        var inventory = await _inventoryService.GetStoreInventoryAsync(storeId, cancellationToken);
        var store = await _storeService.GetStoreByIdAsync(storeId, cancellationToken);
        var products = await _productService.GetProductsAsync(1, 2000, cancellationToken);
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id);
        var productsById = products.ToDictionary(x => x.Id);

        return new ManagerInventoryPageViewModel
        {
            StoreAddress = store.Address,
            CatalogProducts = products
                .OrderBy(x => x.Name)
                .Select(x => new ProductCatalogItemViewModel
                {
                    Id = x.Id,
                    CategoryId = x.CategoryId,
                    CategoryName = categoriesById.TryGetValue(x.CategoryId, out var category) ? category.Name : $"#{x.CategoryId}",
                    Name = x.Name,
                    Price = x.Price,
                    Discount = x.Discount,
                    FinalPrice = x.EffectivePrice,
                    Units = x.Units
                })
                .ToArray(),
            InventoryItems = inventory
                .OrderBy(x => productsById.TryGetValue(x.ProductId, out var product) ? product.Name : x.ProductId.ToString())
                .Select(x =>
                {
                    var product = productsById.TryGetValue(x.ProductId, out var foundProduct) ? foundProduct : null;
                    var categoryName = product is not null && categoriesById.TryGetValue(product.CategoryId, out var category)
                        ? category.Name
                        : "-";

                    return new InventoryItemViewModel
                    {
                        ProductId = x.ProductId,
                        ProductName = product?.Name ?? $"Товар #{x.ProductId}",
                        CategoryName = categoryName,
                        Units = product?.Units ?? "-",
                        Quantity = x.Quantity
                    };
                })
                .ToArray(),
            EditForm = editForm
        };
    }

    private async Task<ManagerDeliveryPageViewModel> BuildDeliveriesPageAsync(long storeId, CancellationToken cancellationToken)
    {
        var orders = await _managerService.GetStoreDeliveryOrdersAsync(storeId, cancellationToken);
        var store = await _storeService.GetStoreByIdAsync(storeId, cancellationToken);
        var couriers = await _staffService.GetCouriersAsync(cancellationToken);
        var courierUsersById = await LoadExistingUsersByIdAsync(couriers.Select(x => x.UserId), cancellationToken);
        var courierLoginsByUserId = courierUsersById.ToDictionary(x => x.Key, x => x.Value.Login);
        var courierNamesByUserId = courierUsersById.ToDictionary(x => x.Key, x => x.Value.FullName);

        return new ManagerDeliveryPageViewModel
        {
            StoreAddress = store.Address,
            Orders = orders
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => MapDelivery(
                    x,
                    x.CourierId.HasValue && couriers.FirstOrDefault(courier => courier.Id == x.CourierId.Value) is { } courierProfile &&
                    courierUsersById.TryGetValue(courierProfile.UserId, out var courierUser)
                        ? $"{courierUser.FullName} ({courierUser.Login})"
                        : null))
                .ToArray(),
            Couriers = couriers
                .OrderBy(x => x.Id)
                .Select(x => new CourierOptionViewModel
                {
                    CourierId = x.Id,
                    UserId = x.UserId,
                    Login = courierLoginsByUserId.TryGetValue(x.UserId, out var courierLogin) ? courierLogin : string.Empty,
                    FullName = courierNamesByUserId.TryGetValue(x.UserId, out var courierName) ? courierName : string.Empty
                })
                .ToArray()
        };
    }

    private async Task EnsureOrderBelongsToStoreAsync(long storeId, long orderId, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetOrdersByStoreAsync(storeId, cancellationToken);
        if (orders.All(x => x.OrderId != orderId))
        {
            throw new ValidationException("Заказ не принадлежит магазину менеджера.");
        }
    }

    private static DeliveryOrderViewModel MapDelivery(Domain.Models.DeliveryOrderDto order, string? courierDisplayName) =>
        new()
        {
            OrderId = order.OrderId,
            StoreAddress = order.StoreAddress,
            CustomerAddress = order.CustomerAddress,
            Status = order.Status.ToString(),
            DeliveryType = order.DeliveryType.ToString(),
            CourierId = order.CourierId,
            CourierDisplayName = courierDisplayName,
            TotalCost = order.TotalCost,
            CreatedAtUtc = order.CreatedAtUtc
        };

    private async Task<Dictionary<long, User>> LoadExistingUsersByIdAsync(
        IEnumerable<long> userIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, User>();

        foreach (var userId in userIds.Distinct())
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(userId, cancellationToken);
                result[user.Id] = user;
            }
            catch (NotFoundException exception)
            {
                _logger.LogWarning(exception, "Manager UI skipped dangling user reference. UserId={UserId}", userId);
            }
        }

        return result;
    }
}
