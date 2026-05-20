using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;
using Supermarket.WebUI.Models.Deliveries;

namespace Supermarket.WebUI.Controllers;

public sealed class CourierController : ActorAwareControllerBase
{
    private readonly ICourierService _courierService;
    private readonly ILogger<CourierController> _logger;
    private readonly IUserService _userService;

    public CourierController(
        ICourierService courierService,
        ILogger<CourierController> logger,
        IStaffService staffService,
        IUserService userService)
        : base(staffService)
    {
        _courierService = courierService;
        _logger = logger;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Courier))
        {
            return Forbid();
        }

        var courier = await GetRequiredCourierProfileAsync(cancellationToken);
        var available = await _courierService.GetAvailableDeliveryOrdersAsync(cancellationToken);
        var active = await _courierService.GetActiveDeliveryOrdersAsync(courier.Id, cancellationToken);
        var courierDisplayName = $"Курьер #{courier.Id}";

        try
        {
            var user = await _userService.GetUserByIdAsync(courier.UserId, cancellationToken);
            courierDisplayName = $"{user.FullName} ({user.Login})";
        }
        catch (NotFoundException exception)
        {
            _logger.LogWarning(exception, "Courier dashboard skipped missing courier user. CourierId={CourierId}; UserId={UserId}", courier.Id, courier.UserId);
        }

        return View(new CourierDashboardViewModel
        {
            CourierDisplayName = courierDisplayName,
            AvailableOrders = available.Select(Map).ToArray(),
            ActiveOrders = active.Select(Map).ToArray()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(long orderId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Courier))
        {
            return Forbid();
        }

        try
        {
            var courier = await GetRequiredCourierProfileAsync(cancellationToken);
            await _courierService.AssignCourierToOrderAsync(courier.Id, orderId, cancellationToken);
            TempData["SuccessMessage"] = $"Заказ #{orderId} принят в доставку.";
            _logger.LogInformation("Courier accepted order. CourierId={CourierId}; OrderId={OrderId}", courier.Id, orderId);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Courier accept failed. OrderId={OrderId}", orderId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(long orderId, CancellationToken cancellationToken)
    {
        if (!IsActorRole(WebActorRole.Courier))
        {
            return Forbid();
        }

        try
        {
            var courier = await GetRequiredCourierProfileAsync(cancellationToken);
            await _courierService.CompleteOwnDeliveryAsync(courier.Id, orderId, cancellationToken);
            TempData["SuccessMessage"] = $"Доставка заказа #{orderId} завершена.";
            _logger.LogInformation("Courier completed order. CourierId={CourierId}; OrderId={OrderId}", courier.Id, orderId);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Courier complete failed. OrderId={OrderId}", orderId);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private static DeliveryOrderViewModel Map(Domain.Models.DeliveryOrderDto order) =>
        new()
        {
            OrderId = order.OrderId,
            StoreAddress = order.StoreAddress,
            CustomerAddress = order.CustomerAddress,
            Status = order.Status.ToString(),
            DeliveryType = order.DeliveryType.ToString(),
            CourierId = order.CourierId,
            TotalCost = order.TotalCost,
            CreatedAtUtc = order.CreatedAtUtc
        };
}
