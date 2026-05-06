using Microsoft.AspNetCore.Mvc;
using Supermarket.Domain.Entities;
using Supermarket.Domain.Exceptions;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Models.Addresses;

namespace Supermarket.WebUI.Controllers;

public sealed class AddressesController : AuthorizedControllerBase
{
    private readonly IAddressService _addressService;
    private readonly ILogger<AddressesController> _logger;

    public AddressesController(IAddressService addressService, ILogger<AddressesController> logger)
    {
        _addressService = addressService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var addresses = await _addressService.GetAddressesByUserIdAsync(GetRequiredUserId(), cancellationToken);
        return View(new AddressListViewModel
        {
            Items = addresses
                .OrderBy(x => x.Id)
                .Select(Map)
                .ToArray()
        });
    }

    [HttpGet]
    public IActionResult Create() => View("Edit", new AddressEditViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AddressEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Edit", model);
        }

        try
        {
            await _addressService.CreateAddressAsync(ToAddress(model), cancellationToken);
            TempData["SuccessMessage"] = "Адрес добавлен.";
            _logger.LogInformation("Address created. UserId={UserId}", GetRequiredUserId());
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Address creation failed. UserId={UserId}", GetRequiredUserId());
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Edit", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id, CancellationToken cancellationToken)
    {
        var address = await _addressService.GetAddressByIdAsync(id, cancellationToken);
        if (address.UserId != GetRequiredUserId())
        {
            return Forbid();
        }

        return View(new AddressEditViewModel
        {
            Id = address.Id,
            City = address.City,
            Street = address.Street,
            House = address.House,
            Apartment = address.Apartment,
            PostalCode = address.PostalCode
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AddressEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _addressService.UpdateAddressAsync(GetRequiredUserId(), ToAddress(model), cancellationToken);
            TempData["SuccessMessage"] = "Адрес обновлён.";
            _logger.LogInformation("Address updated. UserId={UserId}; AddressId={AddressId}", GetRequiredUserId(), model.Id);
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Address update failed. UserId={UserId}; AddressId={AddressId}", GetRequiredUserId(), model.Id);
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        try
        {
            await _addressService.DeleteAddressAsync(GetRequiredUserId(), id, cancellationToken);
            TempData["SuccessMessage"] = "Адрес удалён.";
            _logger.LogInformation("Address deleted. UserId={UserId}; AddressId={AddressId}", GetRequiredUserId(), id);
        }
        catch (DomainException exception)
        {
            _logger.LogWarning(exception, "Address delete failed. UserId={UserId}; AddressId={AddressId}", GetRequiredUserId(), id);
            TempData["SuccessMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private static AddressListItemViewModel Map(Address address) =>
        new()
        {
            Id = address.Id,
            DisplayText = address.DisplayText,
            City = address.City,
            Street = address.Street,
            House = address.House,
            Apartment = address.Apartment,
            PostalCode = address.PostalCode
        };

    private Address ToAddress(AddressEditViewModel model) =>
        new()
        {
            Id = model.Id,
            UserId = GetRequiredUserId(),
            City = model.City,
            Street = model.Street,
            House = model.House,
            Apartment = string.IsNullOrWhiteSpace(model.Apartment) ? null : model.Apartment.Trim(),
            PostalCode = model.PostalCode
        };
}
