using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Api.Endpoints;

public static class AuthEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/auth").AllowAnonymous(); // you can't need a token to get a token

        group.MapPost("/login", Login);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> Login(
        LoginRequest request, AppDbContext db, IPasswordHasher<User> hasher, TokenService tokens,
        CancellationToken ct)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username, ct);

        // The same 401 for an unknown user and a wrong password, so nobody can find out which usernames exist.
        if (user is null
            || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Wrong username or password");
        }

        return TypedResults.Ok(tokens.CreateToken(user));
    }
}