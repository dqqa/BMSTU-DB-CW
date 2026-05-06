using Supermarket.Domain.Entities;
using Supermarket.Domain.Enums;

namespace Supermarket.WebUI.Authentication;

public static class ActorRoleResolver
{
    public static string Resolve(User user, Manager? manager, Courier? courier)
    {
        if (user.Role == UserRole.Administrator)
        {
            return WebActorRole.Administrator;
        }

        if (manager is not null)
        {
            return WebActorRole.Manager;
        }

        if (courier is not null)
        {
            return WebActorRole.Courier;
        }

        return WebActorRole.Customer;
    }
}
