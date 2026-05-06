using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;
using Supermarket.WebUI.Configuration;
using Supermarket.WebUI.Models.Account;

namespace Supermarket.WebUI.Controllers;

public sealed class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AccountController> _logger;
    private readonly IStaffService _staffService;
    private readonly JwtOptions _jwtOptions;

    public AccountController(
        IAuthService authService,
        IJwtTokenService jwtTokenService,
        ILogger<AccountController> logger,
        IOptions<JwtOptions> jwtOptions,
        IStaffService staffService)
    {
        _authService = authService;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
        _jwtOptions = jwtOptions.Value;
        _staffService = staffService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Catalog");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var user = await _authService.LoginAsync(new LoginRequest(model.Email, model.Password), cancellationToken);
            var actorState = await _staffService.GetUserActorStateByIdAsync(user.Id, cancellationToken);
            var actorRole = ActorRoleResolver.Resolve(actorState.User, actorState.ManagerProfile, actorState.CourierProfile);
            var token = _jwtTokenService.CreateToken(user, actorRole);

            Response.Cookies.Append(
                _jwtOptions.CookieName,
                token.AccessToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = false,
                    Expires = token.ExpiresAtUtc
                });

            _logger.LogInformation(
                "Web login successful. UserId={UserId}; ActorRole={ActorRole}; Login={Login}",
                user.Id,
                actorRole,
                user.Login);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Catalog");
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Login failed for Email={Email}", model.Email);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Catalog");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var user = await _authService.RegisterAsync(
                new RegisterUserRequest(model.FullName, model.Email, model.Login, model.Password),
                cancellationToken);

            _logger.LogInformation("Web registration successful. UserId={UserId}; Login={Login}", user.Id, user.Login);
            TempData["SuccessMessage"] = "Регистрация завершена. Теперь можно войти в систему.";
            return RedirectToAction(nameof(Login));
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Registration failed for Login={Login}; Email={Email}", model.Login, model.Email);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        var login = User.GetLogin();
        Response.Cookies.Delete(_jwtOptions.CookieName);
        _logger.LogInformation("Web logout completed. Login={Login}", login);
        return RedirectToAction("Index", "Catalog");
    }
}
