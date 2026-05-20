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
    private readonly IPromotionService _promotionService;
    private readonly IReviewService _reviewService;
    private readonly IUserService _userService;

    public CatalogManagementController(
        ICategoryService categoryService,
        ILogger<CatalogManagementController> logger,
        IProductService productService,
        IPromotionService promotionService,
        IReviewService reviewService,
        IStaffService staffService,
        IUserService userService)
        : base(staffService)
    {
        _categoryService = categoryService;
        _logger = logger;
        _productService = productService;
        _promotionService = promotionService;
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

    [HttpGet]
    public async Task<IActionResult> Promotions(string? productQuery, long? editId, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        return View(await BuildPromotionsPageAsync(new PromotionEditViewModel(), productQuery, editId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePromotion(
        [Bind(Prefix = "EditForm")] PromotionEditViewModel model,
        string? productQuery,
        CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View("Promotions", await BuildPromotionsPageAsync(model, productQuery, model.Id > 0 ? model.Id : null, cancellationToken));
        }

        try
        {
            var promotion = new Promotion
            {
                Id = model.Id,
                Name = model.Name,
                Description = model.Description,
                BadgeText = model.BadgeText,
                StartsAtUtc = NormalizeToUtc(model.StartsAtLocal),
                EndsAtUtc = NormalizeToUtc(model.EndsAtLocal)
            };

            if (model.Id == 0)
            {
                await _promotionService.CreatePromotionAsync(promotion, model.SelectedProductIds, cancellationToken);
                TempData["SuccessMessage"] = "Акция создана.";
            }
            else
            {
                await _promotionService.UpdatePromotionAsync(promotion, model.SelectedProductIds, cancellationToken);
                TempData["SuccessMessage"] = "Акция обновлена.";
            }
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Promotion save failed. PromotionId={PromotionId}", model.Id);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Promotions", await BuildPromotionsPageAsync(model, productQuery, model.Id > 0 ? model.Id : null, cancellationToken));
        }

        return RedirectToAction(nameof(Promotions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePromotion(long id, CancellationToken cancellationToken)
    {
        if (!CanManageCatalog())
        {
            return Forbid();
        }

        try
        {
            await _promotionService.DeletePromotionAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Акция удалена.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Promotion delete failed. PromotionId={PromotionId}", id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Promotions));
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
            var reviewAuthorsById = await LoadExistingUsersByIdAsync(
                details.Reviews.Select(x => x.UserId),
                cancellationToken);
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

    private async Task<PromotionManagementPageViewModel> BuildPromotionsPageAsync(
        PromotionEditViewModel editForm,
        string? productQuery,
        long? editId,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(x => x.Id);
        var normalizedProductQuery = string.IsNullOrWhiteSpace(productQuery) ? null : productQuery.Trim();
        IReadOnlyCollection<Product> products = string.IsNullOrWhiteSpace(normalizedProductQuery)
            ? await _productService.GetProductsAsync(1, 100, cancellationToken)
            : await _productService.SearchProductsAsync(normalizedProductQuery, 100, cancellationToken);

        if (editId.HasValue && editId.Value > 0)
        {
            var promotion = await _promotionService.GetPromotionByIdAsync(editId.Value, cancellationToken);
            var promotionProducts = await _promotionService.GetPromotionProductsAsync(editId.Value, cancellationToken);
            editForm = new PromotionEditViewModel
            {
                Id = promotion.Id,
                Name = promotion.Name,
                Description = promotion.Description,
                BadgeText = promotion.BadgeText,
                StartsAtLocal = promotion.StartsAtUtc.ToLocalTime(),
                EndsAtLocal = promotion.EndsAtUtc.ToLocalTime(),
                SelectedProductIds = promotionProducts.Select(x => x.Id).ToList()
            };
        }

        var promotions = await _promotionService.GetPromotionsAsync(cancellationToken);
        var promotionList = new List<PromotionListItemViewModel>(promotions.Count);
        foreach (var promotion in promotions.OrderByDescending(x => x.StartsAtUtc).ThenBy(x => x.Name))
        {
            var promotionProducts = await _promotionService.GetPromotionProductsAsync(promotion.Id, cancellationToken);
            promotionList.Add(new PromotionListItemViewModel
            {
                Id = promotion.Id,
                Name = promotion.Name,
                Description = promotion.Description,
                BadgeText = promotion.BadgeText,
                StartsAtUtc = promotion.StartsAtUtc,
                EndsAtUtc = promotion.EndsAtUtc,
                ProductCount = promotionProducts.Count,
                IsActiveNow = promotion.IsActiveAt(DateTime.UtcNow)
            });
        }

        return new PromotionManagementPageViewModel
        {
            ProductQuery = normalizedProductQuery,
            IsEditing = editForm.Id > 0,
            EditingPromotionName = editForm.Id > 0 ? editForm.Name : null,
            ProductOptions = products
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
            Promotions = promotionList,
            EditForm = editForm
        };
    }

    private static DateTime NormalizeToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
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
                _logger.LogWarning(exception, "Reviews moderation skipped dangling review author. UserId={UserId}", userId);
            }
        }

        return result;
    }
}
