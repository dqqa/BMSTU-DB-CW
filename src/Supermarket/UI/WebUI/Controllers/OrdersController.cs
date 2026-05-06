using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Enums;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Models.Orders;

namespace Supermarket.WebUI.Controllers;

public sealed class OrdersController : AuthorizedControllerBase
{
    private readonly IAddressService _addressService;
    private readonly ICartService _cartService;
    private readonly ILogger<OrdersController> _logger;
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;
    private readonly IStoreService _storeService;

    public OrdersController(
        IAddressService addressService,
        ICartService cartService,
        ILogger<OrdersController> logger,
        IOrderService orderService,
        IProductService productService,
        IStoreService storeService)
    {
        _addressService = addressService;
        _cartService = cartService;
        _logger = logger;
        _orderService = orderService;
        _productService = productService;
        _storeService = storeService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetOrdersByUserAsync(GetRequiredUserId(), cancellationToken);
        var productIds = orders.SelectMany(x => x.Items).Select(x => x.ProductId).Distinct().ToArray();
        var storeIds = orders.Select(x => x.StoreId).Distinct().ToArray();
        var addressIds = orders.Select(x => x.AddressId).Distinct().ToArray();
        var products = productIds.Length == 0
            ? Array.Empty<Supermarket.Domain.Entities.Product>()
            : await _productService.GetProductsByIdsAsync(productIds, cancellationToken);
        var stores = await Task.WhenAll(storeIds.Select(id => _storeService.GetStoreByIdAsync(id, cancellationToken)));
        var addresses = await Task.WhenAll(addressIds.Select(id => _addressService.GetAddressByIdAsync(id, cancellationToken)));
        var productsById = products.ToDictionary(x => x.Id);
        var storesById = stores.ToDictionary(x => x.Id);
        var addressesById = addresses.ToDictionary(x => x.Id);
        var model = new OrdersIndexViewModel
        {
            Orders = orders.Select(x => Map(x, productsById, storesById, addressesById)).ToArray()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = await BuildCreateViewModelAsync(new CreateOrderFormViewModel(), cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(Prefix = "Form")] CreateOrderFormViewModel form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildCreateViewModelAsync(form, cancellationToken));
        }

        try
        {
            var deliveryType = form.DeliveryType == DeliveryTypeOption.Pickup
                ? DeliveryType.Pickup
                : DeliveryType.Courier;

            var order = await _orderService.CreateOrderAsync(
                new CreateOrderRequest(GetRequiredUserId(), form.StoreId, form.AddressId, deliveryType),
                cancellationToken);

            TempData["SuccessMessage"] = $"Заказ #{order.OrderId} создан.";
            _logger.LogInformation("Order created from WebUI. UserId={UserId}; OrderId={OrderId}", GetRequiredUserId(), order.OrderId);
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Order creation failed. UserId={UserId}", GetRequiredUserId());
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(await BuildCreateViewModelAsync(form, cancellationToken));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(long id, CancellationToken cancellationToken)
    {
        try
        {
            var order = await _orderService.ConfirmOrderAsync(GetRequiredUserId(), id, cancellationToken);
            TempData["SuccessMessage"] = $"Заказ #{order.OrderId} подтверждён.";
            _logger.LogInformation("Order confirmed from WebUI. UserId={UserId}; OrderId={OrderId}", GetRequiredUserId(), id);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Order confirm failed. UserId={UserId}; OrderId={OrderId}", GetRequiredUserId(), id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<CreateOrderPageViewModel> BuildCreateViewModelAsync(
        CreateOrderFormViewModel form,
        CancellationToken cancellationToken)
    {
        var userId = GetRequiredUserId();
        var cart = await _cartService.GetCartByUserIdAsync(userId, cancellationToken);
        var addresses = await _addressService.GetAddressesByUserIdAsync(userId, cancellationToken);
        string? storeAvailabilityMessage = null;

        IReadOnlyCollection<AvailableStoreDto> stores;
        try
        {
            stores = cart.Items.Count == 0
                ? Array.Empty<AvailableStoreDto>()
                : await _orderService.GetAvailableStoresAsync(userId, cancellationToken);
        }
        catch (DomainException exception)
        {
            stores = Array.Empty<AvailableStoreDto>();
            storeAvailabilityMessage = exception.Message;
        }

        if (cart.Items.Count > 0 && stores.Count == 0 && string.IsNullOrWhiteSpace(storeAvailabilityMessage))
        {
            storeAvailabilityMessage = "Нет магазина, который может полностью собрать текущую корзину. Проверьте, что для всех товаров заведены остатки в магазинах.";
        }

        return new CreateOrderPageViewModel
        {
            Form = form,
            HasCartItems = cart.Items.Count > 0,
            StoreAvailabilityMessage = storeAvailabilityMessage,
            Addresses = addresses
                .OrderBy(x => x.Id)
                .Select(x => new AddressOptionViewModel
                {
                    AddressId = x.Id,
                    DisplayText = x.DisplayText
                })
                .ToArray(),
            Stores = stores
                .OrderBy(x => x.StoreId)
                .Select(x => new AvailableStoreViewModel
                {
                    StoreId = x.StoreId,
                    Address = x.Address,
                    EstimatedTotalCost = x.EstimatedTotalCost
                })
                .ToArray()
        };
    }

    private static OrderListItemViewModel Map(
        OrderDto order,
        IReadOnlyDictionary<long, Supermarket.Domain.Entities.Product> productsById,
        IReadOnlyDictionary<long, Supermarket.Domain.Entities.Store> storesById,
        IReadOnlyDictionary<long, Supermarket.Domain.Entities.Address> addressesById) =>
        new()
        {
            OrderId = order.OrderId,
            StoreAddress = storesById.TryGetValue(order.StoreId, out var store) ? store.Address : $"Магазин #{order.StoreId}",
            AddressText = addressesById.TryGetValue(order.AddressId, out var address) ? address.DisplayText : $"Адрес #{order.AddressId}",
            Status = order.Status.ToString(),
            DeliveryType = order.DeliveryType.ToString(),
            CreatedAtUtc = order.CreatedAtUtc,
            PayBeforeUtc = order.PayBeforeUtc,
            TotalCost = order.Items.Sum(x => x.TotalPrice),
            Items = order.Items
                .Select(x => new OrderItemViewModel
                {
                    ProductId = x.ProductId,
                    ProductName = x.ProductName,
                    Units = productsById.TryGetValue(x.ProductId, out var product) ? product.Units : string.Empty,
                    Quantity = x.Quantity,
                    UnitPrice = x.UnitPrice,
                    Discount = x.Discount,
                    TotalPrice = x.TotalPrice
                })
                .ToArray()
        };
}
