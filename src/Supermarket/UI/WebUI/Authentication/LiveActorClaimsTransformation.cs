using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Supermarket.Domain.Services;

namespace Supermarket.WebUI.Authentication;

public sealed class LiveActorClaimsTransformation : IClaimsTransformation
{
    private readonly IStaffService _staffService;

    public LiveActorClaimsTransformation(IStaffService staffService)
    {
        _staffService = staffService;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return principal;
        }

        var userId = principal.GetUserId();
        if (!userId.HasValue)
        {
            return principal;
        }

        var actorState = await _staffService.GetUserActorStateByIdAsync(userId.Value);
        var actorRole = ActorRoleResolver.Resolve(actorState.User, actorState.ManagerProfile, actorState.CourierProfile);

        var transformed = new ClaimsPrincipal(principal.Identities.Select(identity => new ClaimsIdentity(identity)));
        var identityToUpdate = transformed.Identities.FirstOrDefault(identity => identity.IsAuthenticated);
        if (identityToUpdate is null)
        {
            return principal;
        }

        ReplaceClaim(identityToUpdate, ClaimTypes.Name, actorState.User.FullName);
        ReplaceClaim(identityToUpdate, ClaimTypes.Email, actorState.User.Email);
        ReplaceClaim(identityToUpdate, ClaimTypes.Role, actorState.User.Role.ToString());
        ReplaceClaim(identityToUpdate, WebClaimTypes.ActorRole, actorRole);
        ReplaceClaim(identityToUpdate, WebClaimTypes.Login, actorState.User.Login);

        return transformed;
    }

    private static void ReplaceClaim(ClaimsIdentity identity, string claimType, string value)
    {
        foreach (var claim in identity.FindAll(claimType).ToArray())
        {
            identity.RemoveClaim(claim);
        }

        identity.AddClaim(new Claim(claimType, value));
    }
}
