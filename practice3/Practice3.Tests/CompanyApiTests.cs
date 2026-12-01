using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Tests;

[Collection(ApiCollection.Name)]
public class CompanyApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Unknown_company_is_404()
    {
        var response = await _client.GetAsync("/api/companies/974760673");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(response.Headers.Contains("X-Trace-Id"));
    }

    [Fact]
    public async Task Saved_company_is_returned()
    {
        // Arrange through the app's own DbContext: a scope, like the worker does.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Companies.Add(new Company { Orgnr = "923609016", Name = "EQUINOR ASA", OrgForm = "ASA" });
            await db.SaveChangesAsync();
        }

        var company = await _client.GetFromJsonAsync<CompanyDto>("/api/companies/923609016");

        Assert.NotNull(company);
        Assert.Equal("EQUINOR ASA", company.Name);
    }

    [Fact]
    public async Task Search_without_a_token_is_401()
    {
        var response = await _client.GetAsync("/api/companies?name=equinor");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}