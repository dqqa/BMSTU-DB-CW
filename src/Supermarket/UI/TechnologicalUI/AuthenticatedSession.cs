using Supermarket.Domain.Entities;

namespace Supermarket.TechnologicalUI;

public sealed record AuthenticatedSession(
    User User,
    ApplicationActorRole ActorRole,
    Manager? ManagerProfile,
    Courier? CourierProfile);
