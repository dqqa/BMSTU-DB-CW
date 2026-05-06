namespace Supermarket.WebUI.Authentication;

public sealed record JwtTokenEnvelope(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);
