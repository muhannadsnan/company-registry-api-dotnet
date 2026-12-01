using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Practice3.Api.Brreg;
using Practice3.Api.Contracts;
using Practice3.Api.Data;
using Testcontainers.PostgreSql;

namespace Practice3.Tests;

// The whole API in memory (no port, no network), on a real Postgres in a throwaway Docker container.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    // The fake Brreg, public so a test can see which calls were made.
    public FakeBrregHandler Brreg { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development": no appsettings.Development.json (your local DB) and no user-secrets (your key).
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Practice3", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", "a-test-only-signing-key-of-32-chars-plus");

        // Runs after Program.cs's registrations: the BrregClient's HttpClient keeps its base address
        // and resilience handler, but its last handler (the one that would open a socket) is the fake.
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<BrregClient>().ConfigurePrimaryHttpMessageHandler(() => Brreg));
    }

    // xUnit calls this once, before the first test that uses the factory.
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Migrate before the app starts: the worker queries import_runs as soon as the host is up.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
    }

    // A client logged in as a new user with these scopes ("" = none): the user is saved, then the real login runs.
    public async Task<HttpClient> CreateClientWithScopesAsync(string scopes)
    {
        var username = $"test-{Guid.NewGuid():N}"; // a new user per call: tests can't clash on the unique index
        const string password = "test-password";

        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            var user = new User { Username = username, PasswordHash = "", Scopes = scopes };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    // "new": WebApplicationFactory has a DisposeAsync too, returning ValueTask; xUnit wants a Task.
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

// One factory, so one container, shared by every test class marked [Collection(ApiCollection.Name)].
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}