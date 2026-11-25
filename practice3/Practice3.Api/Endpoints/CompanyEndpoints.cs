using Microsoft.AspNetCore.Http.HttpResults;
using Practice3.Api.Contracts;

namespace Practice3.Api.Endpoints;

public static class CompanyEndpoints
{
    private static readonly List<CompanyDto> Companies =
    [
        new("923609016", "Equinor ASA", "ASA"),
        new("974760673", "Brønnøysundregistrene", "ORGL"),
    ];

    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/companies");

        group.MapGet("/", () => Companies);
        group.MapGet("/{orgnr}", GetByOrgnr);
    }

    private static Results<Ok<CompanyDto>, NotFound> GetByOrgnr(string orgnr)
    {
        var company = Companies.FirstOrDefault(c => c.Orgnr == orgnr);
        return company is null ? TypedResults.NotFound() : TypedResults.Ok(company);
    }
}