using Microsoft.AspNetCore.Mvc;

namespace Supermarket.WebUI.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet("/")]
    public IActionResult Index() => RedirectToAction("Index", "Catalog");
}
