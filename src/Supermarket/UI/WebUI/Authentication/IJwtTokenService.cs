using Supermarket.Domain.Models;

namespace Supermarket.WebUI.Authentication;

public interface IJwtTokenService
{
    JwtTokenEnvelope CreateToken(UserDto user, string actorRole);
}
