using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;
using Supermarket.WebUI.Models.Admin;

namespace Supermarket.WebUI.Controllers;

public sealed class AdminController : ActorAwareControllerBase
{
    private readonly ICategoryService _categoryService;
    private readonly IAuthService _authService;
    private readonly ILogger<AdminController> _logger;
    private readonly IStaffService _staffService;
    private readonly IStoreService _storeService;
    private readonly IUserService _userService;

    public AdminController(
        IAuthService authService,
        ICategoryService categoryService,
        ILogger<AdminController> logger,
        IStaffService staffService,
        IStoreService storeService,
        IUserService userService)
        : base(staffService)
    {
        _authService = authService;
        _categoryService = categoryService;
        _logger = logger;
        _staffService = staffService;
        _storeService = storeService;
        _userService = userService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Categories(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        var categories = await _categoryService.GetCategoriesAsync(cancellationToken);
        return View(new AdminCategoriesPageViewModel
        {
            Items = categories.OrderBy(x => x.Id).Select(x => new CategoryItemViewModel { Id = x.Id, Name = x.Name }).ToArray(),
            EditForm = new CategoryEditViewModel()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(
        [Bind(Prefix = "EditForm")] CategoryEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        try
        {
            if (model.Id == 0)
            {
                await _categoryService.CreateCategoryAsync(model.Name, cancellationToken);
                TempData["SuccessMessage"] = "Категория создана.";
            }
            else
            {
                await _categoryService.UpdateCategoryAsync(model.Id, model.Name, cancellationToken);
                TempData["SuccessMessage"] = "Категория обновлена.";
            }
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Category save failed. CategoryId={CategoryId}", model.Id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(long id, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        try
        {
            await _categoryService.DeleteCategoryAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Категория удалена.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Category delete failed. CategoryId={CategoryId}", id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> Stores(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        var stores = await _storeService.GetStoresAsync(1, 200, cancellationToken);
        return View(new AdminStoresPageViewModel
        {
            Items = stores.OrderBy(x => x.Id).Select(MapStore).ToArray(),
            EditForm = new StoreEditViewModel()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveStore(
        [Bind(Prefix = "EditForm")] StoreEditViewModel model,
        CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        try
        {
            var store = new Store
            {
                Id = model.Id,
                Address = model.Address,
                Area = model.Area,
                PhoneNumber = model.PhoneNumber
            };

            if (model.Id == 0)
            {
                await _storeService.CreateStoreAsync(store, cancellationToken);
                TempData["SuccessMessage"] = "Магазин создан.";
            }
            else
            {
                await _storeService.UpdateStoreAsync(store, cancellationToken);
                TempData["SuccessMessage"] = "Магазин обновлён.";
            }
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Store save failed. StoreId={StoreId}", model.Id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Stores));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStore(long id, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        try
        {
            await _storeService.DeleteStoreAsync(id, cancellationToken);
            TempData["SuccessMessage"] = "Магазин удалён.";
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Store delete failed. StoreId={StoreId}", id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Stores));
    }

    [HttpGet]
    public async Task<IActionResult> Staff(string? login, long? managersStoreId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        var model = await BuildStaffPageAsync(login, managersStoreId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(
        [Bind(Prefix = "CreateUserForm")] AdminCreateUserViewModel model,
        CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View("Staff", await BuildStaffPageAsync(null, null, model, cancellationToken));
        }

        try
        {
            var user = await _authService.RegisterAsync(
                new RegisterUserRequest(model.FullName, model.Email, model.Login, model.Password),
                cancellationToken);

            TempData["SuccessMessage"] = $"Пользователь {user.Login} создан.";
            _logger.LogInformation("Admin created user. UserId={UserId}; Login={Login}", user.Id, user.Login);
            return RedirectToAction(nameof(Staff), new { login = user.Login });
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Admin create user failed. Login={Login}; Email={Email}", model.Login, model.Email);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Staff", await BuildStaffPageAsync(null, null, model, cancellationToken));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(StaffRoleUpdateViewModel model, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Administrator))
        {
            return Forbid();
        }

        try
        {
            switch (model.TargetRole)
            {
                case StaffTargetRole.Customer:
                    await _staffService.SetCustomerRoleAsync(model.UserId, cancellationToken);
                    break;
                case StaffTargetRole.Manager:
                    if (!model.StoreId.HasValue)
                    {
                        throw new ValidationException("Для менеджера нужно указать магазин.");
                    }

                    await _staffService.SetManagerRoleAsync(model.UserId, model.StoreId.Value, cancellationToken);
                    break;
                case StaffTargetRole.Courier:
                    await _staffService.SetCourierRoleAsync(model.UserId, cancellationToken);
                    break;
                case StaffTargetRole.Administrator:
                    await _staffService.SetAdministratorRoleAsync(model.UserId, cancellationToken);
                    break;
                case StaffTargetRole.Guest:
                    await _staffService.SetGuestRoleAsync(model.UserId, cancellationToken);
                    break;
            }

            TempData["SuccessMessage"] = "Роль пользователя обновлена.";
            _logger.LogInformation("Staff role updated. TargetUserId={UserId}; Role={Role}", model.UserId, model.TargetRole);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Staff role update failed. TargetUserId={UserId}; Role={Role}", model.UserId, model.TargetRole);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Staff), new { login = model.Login, managersStoreId = model.ManagersStoreId });
    }

    private async Task<AdminStaffPageViewModel> BuildStaffPageAsync(
        string? login,
        long? managersStoreId,
        AdminCreateUserViewModel? createUserForm,
        CancellationToken cancellationToken)
    {
        UserProfileCardViewModel? user = null;

        if (!string.IsNullOrWhiteSpace(login))
        {
            try
            {
                var profile = await _staffService.GetUserProfileByLoginAsync(login.Trim(), cancellationToken);
                user = new UserProfileCardViewModel
                {
                    UserId = profile.UserId,
                    FullName = profile.FullName,
                    Email = profile.Email,
                    Login = profile.Login,
                    Role = profile.ActorRole.ToString(),
                    Phone = profile.Phone,
                    ManagerStoreId = profile.ManagerStoreId,
                    ManagerStoreAddress = profile.ManagerStoreId.HasValue
                        ? (await _storeService.GetStoreByIdAsync(profile.ManagerStoreId.Value, cancellationToken)).Address
                        : null,
                    CourierId = profile.CourierId
                };
            }
            catch (DomainException exception)
            {
                TempData["SuccessMessage"] = exception.Message;
            }
        }

        var stores = await _storeService.GetStoresAsync(1, 200, cancellationToken);
        var selectedStoreId = managersStoreId ?? stores.OrderBy(x => x.Id).FirstOrDefault()?.Id;
        var managers = selectedStoreId.HasValue
            ? await _staffService.GetManagersByStoreAsync(selectedStoreId.Value, cancellationToken)
            : Array.Empty<Manager>();
        var couriers = await _staffService.GetCouriersAsync(cancellationToken);
        var managerUsersById = await LoadExistingUsersByIdAsync(managers.Select(x => x.UserId), cancellationToken);
        var courierUsersById = await LoadExistingUsersByIdAsync(couriers.Select(x => x.UserId), cancellationToken);
        var managerLoginsByUserId = managerUsersById.ToDictionary(x => x.Key, x => x.Value.Login);
        var managerNamesByUserId = managerUsersById.ToDictionary(x => x.Key, x => x.Value.FullName);
        var courierLoginsByUserId = courierUsersById.ToDictionary(x => x.Key, x => x.Value.Login);
        var courierNamesByUserId = courierUsersById.ToDictionary(x => x.Key, x => x.Value.FullName);
        var storesById = stores.ToDictionary(x => x.Id);

        return new AdminStaffPageViewModel
        {
            CreateUserForm = createUserForm ?? new AdminCreateUserViewModel(),
            SearchLogin = login,
            FoundUser = user,
            Stores = stores.OrderBy(x => x.Id).Select(MapStore).ToArray(),
            SelectedManagersStoreId = selectedStoreId,
            Managers = managers.OrderBy(x => x.Id).Select(x => new ManagerCardViewModel
            {
                ManagerId = x.Id,
                UserId = x.UserId,
                Login = managerLoginsByUserId.TryGetValue(x.UserId, out var managerLogin) ? managerLogin : string.Empty,
                FullName = managerNamesByUserId.TryGetValue(x.UserId, out var managerName) ? managerName : string.Empty,
                StoreAddress = storesById.TryGetValue(x.StoreId, out var store) ? store.Address : $"Магазин #{x.StoreId}",
                HiredAtUtc = x.HiredAtUtc
            }).ToArray(),
            Couriers = couriers.OrderBy(x => x.Id).Select(x => new CourierCardViewModel
            {
                CourierId = x.Id,
                UserId = x.UserId,
                Login = courierLoginsByUserId.TryGetValue(x.UserId, out var courierLogin) ? courierLogin : string.Empty,
                FullName = courierNamesByUserId.TryGetValue(x.UserId, out var courierName) ? courierName : string.Empty
            }).ToArray()
        };
    }

    private Task<AdminStaffPageViewModel> BuildStaffPageAsync(
        string? login,
        long? managersStoreId,
        CancellationToken cancellationToken) =>
        BuildStaffPageAsync(login, managersStoreId, null, cancellationToken);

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
                _logger.LogWarning(exception, "Staff page skipped dangling staff profile. UserId={UserId}", userId);
            }
        }

        return result;
    }

    private static StoreCardViewModel MapStore(Store store) =>
        new()
        {
            StoreId = store.Id,
            Address = store.Address,
            Area = store.Area,
            PhoneNumber = store.PhoneNumber
        };
}
