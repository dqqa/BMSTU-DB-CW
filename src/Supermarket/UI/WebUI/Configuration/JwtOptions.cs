namespace Supermarket.WebUI.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Supermarket.WebUI";

    public string Audience { get; set; } = "Supermarket.WebUI";

    public string SigningKey { get; set; } = "supermarket-dev-signing-key-change-me";

    public int AccessTokenLifetimeMinutes { get; set; } = 120;

    public string CookieName { get; set; } = "supermarket_access_token";
}
