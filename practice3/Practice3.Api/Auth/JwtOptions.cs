using System.ComponentModel.DataAnnotations;

namespace Practice3.Api.Auth;

// The "Jwt" section of the configuration, typed and validated at startup.
public class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    // HMAC-SHA256 needs at least 256 bits. Never in appsettings.json: user-secrets locally, an env var in production.
    [Required, MinLength(32)]
    public string SigningKey { get; set; } = "";

    [Range(1, 1440)]
    public int LifetimeMinutes { get; set; } = 120;
}