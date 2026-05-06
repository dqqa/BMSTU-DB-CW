using Supermarket.Domain.Entities;
using Supermarket.Domain.Models;
using Supermarket.Domain.Services;
using Supermarket.WebUI.Authentication;

namespace Supermarket.WebUI.Controllers;

public abstract class ActorAwareControllerBase : AuthorizedControllerBase
{
    private readonly IStaffService _staffService;

    protected ActorAwareControllerBase(IStaffService staffService)
    {
        _staffService = staffService;
    }

    protected string? GetCurrentActorRole() => User.GetActorRole();

    protected bool IsActorRole(params string[] actorRoles) =>
        actorRoles.Contains(GetCurrentActorRole(), StringComparer.Ordinal);

    protected async Task<UserActorState> GetCurrentActorStateAsync(CancellationToken cancellationToken) =>
        await _staffService.GetUserActorStateByIdAsync(GetRequiredUserId(), cancellationToken);

    protected async Task<Manager> GetRequiredManagerProfileAsync(CancellationToken cancellationToken)
    {
        var state = await GetCurrentActorStateAsync(cancellationToken);
        return state.ManagerProfile ?? throw new InvalidOperationException("Manager profile is required.");
    }

    protected async Task<Courier> GetRequiredCourierProfileAsync(CancellationToken cancellationToken)
    {
        var state = await GetCurrentActorStateAsync(cancellationToken);
        return state.CourierProfile ?? throw new InvalidOperationException("Courier profile is required.");
    }
}
