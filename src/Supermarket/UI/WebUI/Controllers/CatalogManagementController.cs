using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;
using Supermarket.WebUI.Models.Catalog;
using Supermarket.WebUI.Models.Management;

namespace Supermarket.WebUI.Controllers;

public sealed class CatalogManagementController : ActorAwareControllerBase
{
    private readonly ICategoryService _categoryService;
    private readonly ILogger<CatalogManagementController> _logger;
    private readonly IProductService _productService;
    private readonly IReviewService _reviewService;

    public CatalogManagementController(
        ICategoryService categoryService,
        ILogger<CatalogManagementController> logger,
        IProductService productService,
        IReviewService reviewService,
        IStaffService staffService)
        : base(staffService)
    {
        _categoryService = categoryService;
        _logger = logger;
        _productService = productService;
        _reviewService = reviewService;
    }

    [HttpGet]
    public async Task<IActionResult> Products(CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        return View(await BuildProductsPageAsync(new ProductEditViewModel(), cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProduct(
        [Bind(Prefix = "EditForm")] ProductEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View("Products", await BuildProductsPageAsync(model, cancellationToken));
        }

        try
        {
            var product = new Product
            {
                Id = model.Id,
                CategoryId = model.CategoryId,
                Name = model.Name,
                Price = model.Price,
                Units = model.Units,
                Discount = model.Discount
            };

            if (model.Id == 0)
            {
                await _productService.CreateProductAsync(product, cancellationToken);
                TempData["SuccessMessage"] = "Товар создан.";
            }
            else
            {
                await _productService.UpdateProductAsync(product, cancellationToken);
                TempData["SuccessMessage"] = "Товар обновлён.";
            }
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Product save failed. ProductId={ProductId}", model.Id);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Products", await BuildProductsPageAsync(model, cancellationToken));
        }

        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(long id, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        try
        {
            await _productService.DeleteProductAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Товар удалён.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Product delete failed. ProductId={ProductId}", id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> Reviews(long? productId, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        return View(await BuildReviewsPageAsync(productId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(long productId, long reviewId, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        try
        {
            await _reviewService.DeleteReviewAsModeratorAsync(reviewId, cancellationToken);
            TempData["SuccessMessage"] = "Отзыв удалён модератором.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Moderator review delete failed. ReviewId={ReviewId}", reviewId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Reviews), new { productId });
    }

    private bool CanManageCatalog() =>
        IsActorRole(WebActorRole.Manager, WebActorRole.Administrator);

    private async Task<ProductManagementPageViewModel> BuildProductsPageAsync(
        ProductEditViewModel editForm,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        var products = await _productService.GetProductsAsync(1, 200, cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id);

        return new ProductManagementPageViewModel
        {
            Categories = categories
                .OrderBy(x => x.Name)
                .Select(x => new ProductCategoryOptionViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToArray(),
            Products = products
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
            EditForm = editForm
        };
    }

    private async Task<ModerationReviewsPageViewModel> BuildReviewsPageAsync(
        long? productId,
        CancellationToken cancellationToken)
    {
        if (!productId.HasValue)
        {
            return new ModerationReviewsPageViewModel();
        }

        try
        {
            var details = await _reviewService.GetProductDetailsAsync(productId.Value, cancellationToken);
            return new ModerationReviewsPageViewModel
            {
                ProductId = details.ProductId,
                ProductName = details.Name,
                Reviews = details.Reviews
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .Select(x => new ProductReviewViewModel
                    {
                        ReviewId = x.ReviewId,
                        UserId = x.UserId,
                        Text = x.Text,
                        Rating = x.Rating,
                        CreatedAtUtc = x.CreatedAtUtc
                    })
                    .ToArray()
            };
        }
        catch (DomainException exception)
        {
            return new ModerationReviewsPageViewModel
            {
                ProductId = productId,
                ErrorMessage = exception.Message
            };
        }
    }
}
