using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Api.Auth;

public class TokenService(IOptions<JwtOptions> options)
{
    // Used here to sign, and in 8b to validate: the same key both ways (HMAC is symmetric).
    public static SymmetricSecurityKey CreateSigningKey(JwtOptions jwt) =>
        new(Encoding.UTF8.GetBytes(jwt.SigningKey));

    public LoginResponse CreateToken(User user)
    {
        var jwt = options.Value;
        var scopes = user.Scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(jwt.LifetimeMinutes);

        // A claim is one fact about the user. One "scope" claim per scope.
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("name", user.Username),
        };
        claims.AddRange(scopes.Select(scope => new Claim("scope", scope)));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(CreateSigningKey(jwt), SecurityAlgorithms.HmacSha256)
        });

        return new LoginResponse(token, expiresAt, user.Username, scopes);
    }
}