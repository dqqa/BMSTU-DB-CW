using System.Security.Claims;

namespace Supermarket.WebUI.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static long? GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out var userId) ? userId : null;
    }

    public static string? GetActorRole(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(WebClaimTypes.ActorRole);

    public static string? GetLogin(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(WebClaimTypes.Login);
}
