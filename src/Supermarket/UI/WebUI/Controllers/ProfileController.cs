using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Models.Profile;

namespace Supermarket.WebUI.Controllers;

public sealed class ProfileController : AuthorizedControllerBase
{
    private readonly ILogger<ProfileController> _logger;
    private readonly IUserService _userService;

    public ProfileController(ILogger<ProfileController> logger, IUserService userService)
    {
        _logger = logger;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await _userService.GetUserByIdAsync(GetRequiredUserId(), cancellationToken);
        var model = new ProfilePageViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Login = user.Login,
            Phone = user.Phone,
            Role = user.Role.ToString(),
            Contact = new UpdateContactInfoViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone
            },
            Password = new ChangePasswordViewModel()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateContact(
        [Bind(Prefix = "Contact")] UpdateContactInfoViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var page = await BuildPageModelAsync(model, new ChangePasswordViewModel(), cancellationToken);
            return View("Index", page);
        }

        try
        {
            await _userService.UpdateContactInfoAsync(
                GetRequiredUserId(),
                model.FullName,
                model.Email,
                model.Phone,
                cancellationToken);

            TempData["SuccessMessage"] = "Профиль обновлён.";
            _logger.LogInformation("Profile contact info updated. UserId={UserId}", GetRequiredUserId());
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Profile update failed. UserId={UserId}", GetRequiredUserId());
            ModelState.AddModelError(string.Empty, exception.Message);
            var page = await BuildPageModelAsync(model, new ChangePasswordViewModel(), cancellationToken);
            return View("Index", page);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        [Bind(Prefix = "Password")] ChangePasswordViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var page = await BuildPageModelAsync(new UpdateContactInfoViewModel(), model, cancellationToken);
            return View("Index", page);
        }

        try
        {
            await _userService.ChangePasswordAsync(
                GetRequiredUserId(),
                model.CurrentPassword,
                model.NewPassword,
                cancellationToken);

            TempData["SuccessMessage"] = "Пароль изменён.";
            _logger.LogInformation("Password changed. UserId={UserId}", GetRequiredUserId());
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Password change failed. UserId={UserId}", GetRequiredUserId());
            ModelState.AddModelError(string.Empty, exception.Message);
            var page = await BuildPageModelAsync(new UpdateContactInfoViewModel(), model, cancellationToken);
            return View("Index", page);
        }
    }

    private async Task<ProfilePageViewModel> BuildPageModelAsync(
        UpdateContactInfoViewModel contact,
        ChangePasswordViewModel password,
        CancellationToken cancellationToken)
    {
        var user = await _userService.GetUserByIdAsync(GetRequiredUserId(), cancellationToken);
        contact.FullName = string.IsNullOrWhiteSpace(contact.FullName) ? user.FullName : contact.FullName;
        contact.Email = string.IsNullOrWhiteSpace(contact.Email) ? user.Email : contact.Email;
        contact.Phone ??= user.Phone;

        return new ProfilePageViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Login = user.Login,
            Phone = user.Phone,
            Role = user.Role.ToString(),
            Contact = contact,
            Password = password
        };
    }
}
