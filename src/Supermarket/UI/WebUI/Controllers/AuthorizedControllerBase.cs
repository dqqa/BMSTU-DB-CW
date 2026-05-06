using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supermarket.WebUI.Authentication;

namespace Supermarket.WebUI.Controllers;

[Authorize]
public abstract class AuthorizedControllerBase : Controller
{
    protected long GetRequiredUserId()
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            throw new InvalidOperationException("Authenticated user id claim is missing.");
        }

        return userId.Value;
    }
}
