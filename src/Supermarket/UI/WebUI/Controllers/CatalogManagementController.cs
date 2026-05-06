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
    private readonly IUserService _userService;

    public CatalogManagementController(
        ICategoryService categoryService,
        ILogger<CatalogManagementController> logger,
        IProductService productService,
        IReviewService reviewService,
        IStaffService staffService,
        IUserService userService)
        : base(staffService)
    {
        _categoryService = categoryService;
        _logger = logger;
        _productService = productService;
        _reviewService = reviewService;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Products(string? query, long? editId, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        return View(await BuildProductsPageAsync(new ProductEditViewModel(), query, editId, cancellationToken));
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
            return View("Products", await BuildProductsPageAsync(model, null, model.Id > 0 ? model.Id : null, cancellationToken));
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
            return View("Products", await BuildProductsPageAsync(model, null, model.Id > 0 ? model.Id : null, cancellationToken));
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
    public async Task<IActionResult> Reviews(string? query, long? productId, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        if (productId.HasValue && productId.Value <= 0)
        {
            productId = null;
        }

        return View(await BuildReviewsPageAsync(query, productId, cancellationToken));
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
        string? query,
        long? editId,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id);
        var normalizedQuery = string.IsNullOrWhiteSpace(query) ? null : query.Trim();

        IReadOnlyCollection<Product> searchResults;
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            searchResults = await _productService.GetProductsAsync(1, 30, cancellationToken);
        }
        else
        {
            searchResults = await _productService.SearchProductsAsync(normalizedQuery, 50, cancellationToken);
        }

        if (editId.HasValue && editId.Value > 0)
        {
            var product = await _productService.GetProductByIdAsync(editId.Value, cancellationToken);
            editForm = new ProductEditViewModel
            {
                Id = product.Id,
                CategoryId = product.CategoryId,
                Name = product.Name,
                Price = product.Price,
                Units = product.Units,
                Discount = product.Discount
            };
        }

        return new ProductManagementPageViewModel
        {
            SearchQuery = normalizedQuery,
            IsEditing = editForm.Id > 0,
            EditingProductName = editForm.Id > 0 ? editForm.Name : null,
            Categories = categories
                .OrderBy(x => x.Name)
                .Select(x => new ProductCategoryOptionViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToArray(),
            SearchResults = searchResults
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
        string? query,
        long? productId,
        CancellationToken cancellationToken)
    {
        var normalizedQuery = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id, x => x.Name);
        var foundProducts = string.IsNullOrWhiteSpace(normalizedQuery)
            ? Array.Empty<Product>()
            : await _productService.SearchProductsAsync(normalizedQuery, 30, cancellationToken);

        if (!productId.HasValue)
        {
            return new ModerationReviewsPageViewModel
            {
                SearchQuery = normalizedQuery,
                FoundProducts = foundProducts
                    .OrderBy(x => x.Name)
                    .Select(x => new ProductCatalogItemViewModel
                    {
                        Id = x.Id,
                        CategoryId = x.CategoryId,
                        CategoryName = categoriesById.TryGetValue(x.CategoryId, out var category) ? category : $"#{x.CategoryId}",
                        Name = x.Name,
                        Price = x.Price,
                        Discount = x.Discount,
                        FinalPrice = x.EffectivePrice,
                        Units = x.Units
                    })
                    .ToArray()
            };
        }

        try
        {
            var details = await _reviewService.GetProductDetailsAsync(productId.Value, cancellationToken);
            var reviewAuthors = await Task.WhenAll(details.Reviews.Select(x => x.UserId).Distinct().Select(id => _userService.GetUserByIdAsync(id, cancellationToken)));
            var reviewAuthorsById = reviewAuthors.ToDictionary(x => x.Id);
            return new ModerationReviewsPageViewModel
            {
                SearchQuery = normalizedQuery,
                ProductId = details.ProductId,
                ProductName = details.Name,
                FoundProducts = foundProducts
                    .OrderBy(x => x.Name)
                    .Select(x => new ProductCatalogItemViewModel
                    {
                        Id = x.Id,
                        CategoryId = x.CategoryId,
                        CategoryName = categoriesById.TryGetValue(x.CategoryId, out var category) ? category : $"#{x.CategoryId}",
                        Name = x.Name,
                        Price = x.Price,
                        Discount = x.Discount,
                        FinalPrice = x.EffectivePrice,
                        Units = x.Units
                    })
                    .ToArray(),
                Reviews = details.Reviews
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .Select(x => new ProductReviewViewModel
                    {
                        ReviewId = x.ReviewId,
                        UserId = x.UserId,
                        AuthorDisplayName = reviewAuthorsById.TryGetValue(x.UserId, out var author)
                            ? $"{author.FullName} ({author.Login})"
                            : $"Пользователь #{x.UserId}",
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
                SearchQuery = normalizedQuery,
                ProductId = productId,
                FoundProducts = foundProducts
                    .OrderBy(x => x.Name)
                    .Select(x => new ProductCatalogItemViewModel
                    {
                        Id = x.Id,
                        CategoryId = x.CategoryId,
                        CategoryName = categoriesById.TryGetValue(x.CategoryId, out var category) ? category : $"#{x.CategoryId}",
                        Name = x.Name,
                        Price = x.Price,
                        Discount = x.Discount,
                        FinalPrice = x.EffectivePrice,
                        Units = x.Units
                    })
                    .ToArray(),
                ErrorMessage = exception.Message
            };
        }
    }
}
