using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Tests;

// What the deployed site relies on: the health check, the public data it shows, and its users.
[Collection(ApiCollection.Name)]
public class DeployTests(ApiFactory factory)
{
    [Fact]
    public async Task Health_is_200_without_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_person_shows_the_birth_year_only()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Persons.Add(new Person { Name = "BIRTHYEAR TESTESEN", BirthDate = new DateOnly(1975, 6, 30) });
            await db.SaveChangesAsync();
        }
        var client = await factory.CreateClientWithScopesAsync(Scopes.Read);

        var json = await client.GetStringAsync("/api/persons?name=birthyear testesen");

        Assert.Contains("\"birthYear\":1975", json);
        Assert.DoesNotContain("1975-06-30", json);
    }

    [Fact]
    public async Task The_seeder_creates_users_that_can_log_in_and_leaves_existing_ones_alone()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seed:ReaderPassword"] = "seed-test-password" })
            .Build();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            await UserSeeder.SeedAsync(db, hasher, config);
            await UserSeeder.SeedAsync(db, hasher, config); // a restart: no duplicate, no error
        }

        var login = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new LoginRequest("demo-reader", "seed-test-password"));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal([Scopes.Read], body!.Scopes); // read only: the demo account can't start imports
    }
}
