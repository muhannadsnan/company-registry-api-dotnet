using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Tests;

[Collection(ApiCollection.Name)]
public class ErrorTests(ApiFactory factory)
{
    // A password hasher that always throws: a stand-in for any bug or outage we didn't plan for.
    private class ThrowingHasher : IPasswordHasher<User>
    {
        public string HashPassword(User user, string password) =>
            throw new InvalidOperationException("Simulated failure: secret details");

        public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword) =>
            throw new InvalidOperationException("Simulated failure: secret details");
    }

    [Fact]
    public async Task An_unexpected_exception_returns_a_ProblemDetails_500_without_internals()
    {
        // The same API, with one service swapped for the throwing one.
        var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IPasswordHasher<User>, ThrowingHasher>()));

        var username = $"test-{Guid.NewGuid():N}";
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(new User { Username = username, PasswordHash = "not-used", Scopes = "" });
            await db.SaveChangesAsync();
        }

        // The login finds the user, then the hasher throws.
        var response = await app.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "any"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.Contains("X-Trace-Id")); // kept on an error response too
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("traceId", body);              // something to quote when you report it
        Assert.DoesNotContain("secret details", body); // the exception's message stays in the log
    }
}