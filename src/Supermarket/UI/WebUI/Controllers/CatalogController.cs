using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;
using Supermarket.WebUI.Models.Catalog;

namespace Supermarket.WebUI.Controllers;

public sealed class CatalogController : Controller
{
    private const int CatalogPageSize = 24;
    private readonly ILogger<CatalogController> _logger;
    private readonly IProductService _productService;
    private readonly IReviewService _reviewService;
    private readonly IUserService _userService;

    public CatalogController(
        ILogger<CatalogController> logger,
        IProductService productService,
        IReviewService reviewService,
        IUserService userService)
    {
        _logger = logger;
        _productService = productService;
        _reviewService = reviewService;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? query, int page = 1, CancellationToken cancellationToken = default)
    {
        if (page <= 0)
        {
            page = 1;
        }

        var products = string.IsNullOrWhiteSpace(query)
            ? await _productService.GetProductsAsync(page, CatalogPageSize + 1, cancellationToken)
            : await _productService.SearchProductsAsync(query.Trim(), page, CatalogPageSize + 1, cancellationToken);

        var hasNextPage = products.Count > CatalogPageSize;
        var visibleProducts = products
            .Take(CatalogPageSize)
            .OrderBy(x => x.Name)
            .ToArray();

        var model = new CatalogIndexViewModel
        {
            Query = query,
            Page = page,
            PageSize = CatalogPageSize,
            HasNextPage = hasNextPage,
            Products = visibleProducts
                .Select(x => new ProductListItemViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Price = x.Price,
                    Discount = x.Discount,
                    FinalPrice = x.EffectivePrice,
                    Units = x.Units,
                    ActivePromotions = x.Promotions
                        .Where(promotion => promotion.IsActiveAt(DateTime.UtcNow))
                        .OrderBy(promotion => promotion.StartsAtUtc)
                        .Select(promotion => new PromotionBadgeViewModel
                        {
                            Id = promotion.Id,
                            Name = promotion.Name,
                            BadgeText = promotion.BadgeText,
                            StartsAtUtc = promotion.StartsAtUtc,
                            EndsAtUtc = promotion.EndsAtUtc
                        })
                        .ToArray()
                })
                .ToArray()
        };

        _logger.LogInformation(
            "Catalog page opened. Query={Query}; Page={Page}; ProductCount={Count}; HasNextPage={HasNextPage}",
            query,
            page,
            model.Products.Count,
            model.HasNextPage);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        var details = await _reviewService.GetProductDetailsAsync(id, cancellationToken);
        var currentUserId = User.GetUserId();
        var reviewAuthors = await LoadReviewAuthorsAsync(details.Reviews.Select(x => x.UserId), cancellationToken);
        var ownReview = currentUserId.HasValue
            ? details.Reviews.FirstOrDefault(x => x.UserId == currentUserId.Value)
            : null;
        var model = new ProductDetailsViewModel
        {
            ProductId = details.ProductId,
            Name = details.Name,
            Units = (await _productService.GetProductByIdAsync(id, cancellationToken)).Units,
            Price = details.Price,
            Discount = details.Discount,
            FinalPrice = details.FinalPrice,
            AverageRating = details.AverageRating,
            ActivePromotions = details.Promotions
                .Where(x => x.StartsAtUtc <= DateTime.UtcNow && DateTime.UtcNow <= x.EndsAtUtc)
                .OrderBy(x => x.StartsAtUtc)
                .Select(x => new PromotionBadgeViewModel
                {
                    Id = x.PromotionId,
                    Name = x.Name,
                    BadgeText = x.BadgeText,
                    StartsAtUtc = x.StartsAtUtc,
                    EndsAtUtc = x.EndsAtUtc
                })
                .ToArray(),
            Reviews = details.Reviews
                .Select(x => new ProductReviewViewModel
                {
                    ReviewId = x.ReviewId,
                    UserId = x.UserId,
                    AuthorDisplayName = reviewAuthors.TryGetValue(x.UserId, out var author)
                        ? $"{author.FullName} ({author.Login})"
                        : $"Пользователь #{x.UserId}",
                    Text = x.Text,
                    Rating = x.Rating,
                    CreatedAtUtc = x.CreatedAtUtc
                })
                .ToArray(),
            CanManageOwnReview = currentUserId.HasValue,
            HasOwnReview = ownReview is not null,
            ReviewForm = new EditReviewViewModel
            {
                ProductId = details.ProductId,
                Rating = ownReview?.Rating ?? 5,
                Text = ownReview?.Text ?? string.Empty
            }
        };

        _logger.LogInformation("Product details opened. ProductId={ProductId}", id);
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReview(
        [Bind(Prefix = "ReviewForm")] EditReviewViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await ReturnDetailsWithErrorsAsync(model.ProductId, model, cancellationToken);
        }

        try
        {
            await _reviewService.CreateReviewAsync(
                User.GetUserId()!.Value,
                new CreateReviewRequest(model.ProductId, model.Rating, model.Text),
                cancellationToken);
            TempData["SuccessMessage"] = "Отзыв создан.";
            return RedirectToAction(nameof(Details), new { id = model.ProductId });
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Create review failed. ProductId={ProductId}", model.ProductId);
            ModelState.AddModelError(string.Empty, exception.Message);
            return await ReturnDetailsWithErrorsAsync(model.ProductId, model, cancellationToken);
        }
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReview(
        [Bind(Prefix = "ReviewForm")] EditReviewViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await ReturnDetailsWithErrorsAsync(model.ProductId, model, cancellationToken);
        }

        try
        {
            await _reviewService.UpdateOwnReviewAsync(
                User.GetUserId()!.Value,
                new CreateReviewRequest(model.ProductId, model.Rating, model.Text),
                cancellationToken);
            TempData["SuccessMessage"] = "Отзыв обновлён.";
            return RedirectToAction(nameof(Details), new { id = model.ProductId });
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Update review failed. ProductId={ProductId}", model.ProductId);
            ModelState.AddModelError(string.Empty, exception.Message);
            return await ReturnDetailsWithErrorsAsync(model.ProductId, model, cancellationToken);
        }
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(long productId, CancellationToken cancellationToken)
    {
        try
        {
            await _reviewService.DeleteOwnReviewAsync(User.GetUserId()!.Value, productId, cancellationToken);
            TempData["SuccessMessage"] = "Отзыв удалён.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Delete review failed. ProductId={ProductId}", productId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id = productId });
    }

    private async Task<IActionResult> ReturnDetailsWithErrorsAsync(
        long productId,
        EditReviewViewModel reviewForm,
        CancellationToken cancellationToken)
    {
        var details = await _reviewService.GetProductDetailsAsync(productId, cancellationToken);
        var currentUserId = User.GetUserId();
        var reviewAuthors = await LoadReviewAuthorsAsync(details.Reviews.Select(x => x.UserId), cancellationToken);
        var ownReview = currentUserId.HasValue
            ? details.Reviews.FirstOrDefault(x => x.UserId == currentUserId.Value)
            : null;

        return View("Details", new ProductDetailsViewModel
        {
            ProductId = details.ProductId,
            Name = details.Name,
            Units = (await _productService.GetProductByIdAsync(productId, cancellationToken)).Units,
            Price = details.Price,
            Discount = details.Discount,
            FinalPrice = details.FinalPrice,
            AverageRating = details.AverageRating,
            ActivePromotions = details.Promotions
                .Where(x => x.StartsAtUtc <= DateTime.UtcNow && DateTime.UtcNow <= x.EndsAtUtc)
                .OrderBy(x => x.StartsAtUtc)
                .Select(x => new PromotionBadgeViewModel
                {
                    Id = x.PromotionId,
                    Name = x.Name,
                    BadgeText = x.BadgeText,
                    StartsAtUtc = x.StartsAtUtc,
                    EndsAtUtc = x.EndsAtUtc
                })
                .ToArray(),
            Reviews = details.Reviews
                .Select(x => new ProductReviewViewModel
                {
                    ReviewId = x.ReviewId,
                    UserId = x.UserId,
                    AuthorDisplayName = reviewAuthors.TryGetValue(x.UserId, out var author)
                        ? $"{author.FullName} ({author.Login})"
                        : $"Пользователь #{x.UserId}",
                    Text = x.Text,
                    Rating = x.Rating,
                    CreatedAtUtc = x.CreatedAtUtc
                })
                .ToArray(),
            CanManageOwnReview = currentUserId.HasValue,
            HasOwnReview = ownReview is not null,
            ReviewForm = reviewForm
        });
    }

    private async Task<Dictionary<long, Supermarket.Domain.Entities.User>> LoadReviewAuthorsAsync(
        IEnumerable<long> userIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, Supermarket.Domain.Entities.User>();

        foreach (var userId in userIds.Distinct())
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(userId, cancellationToken);
                result[user.Id] = user;
            }
            catch (NotFoundException exception)
            {
                _logger.LogWarning(exception, "Catalog skipped dangling review author. UserId={UserId}", userId);
            }
        }

        return result;
    }
}
