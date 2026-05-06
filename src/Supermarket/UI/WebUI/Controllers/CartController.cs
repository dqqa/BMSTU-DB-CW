using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Formatting;
using Supermarket.WebUI.Models.Cart;

namespace Supermarket.WebUI.Controllers;

public sealed class CartController : AuthorizedControllerBase
{
    private readonly ICartService _cartService;
    private readonly ILogger<CartController> _logger;
    private readonly IProductService _productService;

    public CartController(ICartService cartService, ILogger<CartController> logger, IProductService productService)
    {
        _cartService = cartService;
        _logger = logger;
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await BuildViewModelAsync(cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(long productId, double quantity = 1, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        try
        {
            await ValidateQuantityAsync(productId, quantity, cancellationToken);
            await _cartService.AddToCartAsync(GetRequiredUserId(), productId, quantity, cancellationToken);
            TempData["SuccessMessage"] = "Товар добавлен в корзину.";
            _logger.LogInformation("Product added to cart. UserId={UserId}; ProductId={ProductId}; Quantity={Quantity}", GetRequiredUserId(), productId, quantity);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Add to cart failed. UserId={UserId}; ProductId={ProductId}", GetRequiredUserId(), productId);
            TempData["SuccessMessage"] = exception.Message;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(long productId, double quantity, CancellationToken cancellationToken)
    {
        try
        {
            await ValidateQuantityAsync(productId, quantity, cancellationToken);
            await _cartService.UpdateCartItemAsync(GetRequiredUserId(), productId, quantity, cancellationToken);
            TempData["SuccessMessage"] = "Количество обновлено.";
            _logger.LogInformation("Cart item updated. UserId={UserId}; ProductId={ProductId}; Quantity={Quantity}", GetRequiredUserId(), productId, quantity);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Cart update failed. UserId={UserId}; ProductId={ProductId}", GetRequiredUserId(), productId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(long productId, CancellationToken cancellationToken)
    {
        try
        {
            await _cartService.RemoveFromCartAsync(GetRequiredUserId(), productId, cancellationToken);
            TempData["SuccessMessage"] = "Позиция удалена из корзины.";
            _logger.LogInformation("Cart item removed. UserId={UserId}; ProductId={ProductId}", GetRequiredUserId(), productId);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Cart remove failed. UserId={UserId}; ProductId={ProductId}", GetRequiredUserId(), productId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        await _cartService.ClearCartAsync(GetRequiredUserId(), cancellationToken);
        TempData["SuccessMessage"] = "Корзина очищена.";
        _logger.LogInformation("Cart cleared. UserId={UserId}", GetRequiredUserId());
        return RedirectToAction(nameof(Index));
    }

    private async Task<CartPageViewModel> BuildViewModelAsync(CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetCartByUserIdAsync(GetRequiredUserId(), cancellationToken);
        var products = await _productService.GetProductsByIdsAsync(cart.Items.Select(x => x.ProductId).Distinct().ToArray(), cancellationToken);
        var productsById = products.ToDictionary(x => x.Id);

        var items = cart.Items
            .OrderBy(x => x.ProductId)
            .Select(item =>
            {
                productsById.TryGetValue(item.ProductId, out var product);
                var unitPrice = product?.Price ?? 0m;
                var discount = product?.Discount ?? 0m;
                var finalPrice = product?.EffectivePrice ?? 0m;

                return new CartItemViewModel
                {
                    ProductId = item.ProductId,
                    ProductName = product?.Name ?? $"Товар #{item.ProductId}",
                    Quantity = item.Quantity,
                    Units = product?.Units ?? string.Empty,
                    UnitPrice = unitPrice,
                    Discount = discount,
                    FinalUnitPrice = finalPrice,
                    TotalPrice = finalPrice * (decimal)item.Quantity
                };
            })
            .ToArray();

        return new CartPageViewModel
        {
            Items = items,
            TotalCost = items.Sum(x => x.TotalPrice)
        };
    }

    private async Task ValidateQuantityAsync(long productId, double quantity, CancellationToken cancellationToken)
    {
        var product = await _productService.GetProductByIdAsync(productId, cancellationToken);
        if (!DisplayFormats.AllowsFractionalQuantity(product.Units) && Math.Abs(quantity - Math.Round(quantity)) > 0.000001d)
        {
            throw new ValidationException("Для товаров в штуках количество должно быть целым.");
        }
    }
}
