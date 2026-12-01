using System.Net;
using System.Net.Http.Json;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;

namespace Practice3.Tests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory factory)
{
    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]  // no token: who are you? (authentication)
    [InlineData("", HttpStatusCode.Forbidden)]       // a valid token, no scope: you may not (authorisation)
    [InlineData(Scopes.Read, HttpStatusCode.OK)]
    public async Task Person_search_needs_the_read_scope(string? scopes, HttpStatusCode expected)
    {
        var client = scopes is null ? factory.CreateClient() : await factory.CreateClientWithScopesAsync(scopes);

        var response = await client.GetAsync("/api/persons?name=nordmann");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Starting_an_import_needs_the_import_scope()
    {
        var reader = await factory.CreateClientWithScopesAsync(Scopes.Read);

        var response = await reader.PostAsync("/api/imports", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_user_gets_401()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody", "wrong"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}