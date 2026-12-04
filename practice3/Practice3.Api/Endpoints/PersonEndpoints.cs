using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Api.Endpoints;

public static class PersonEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/persons").RequireAuthorization(Scopes.Read);

        group.MapGet("/", Search);
    }

    // GET /api/persons?name=hansen: persons whose name contains the text, each with their companies.
    private static async Task<Ok<PageResult<PersonDto>>> Search(
        [AsParameters] PersonSearchQuery query, AppDbContext db, CancellationToken ct)
    {
        var persons = db.Persons
            .AsNoTracking()
            .Where(p => EF.Functions.ILike(p.Name, $"%{query.Name}%"));

        var total = await persons.CountAsync(ct);

        // The nested Select (p.Roles → r.Company) is still one SQL query: EF joins roles and companies
        // for the persons on this page. No N+1: not one extra query per person.
        var items = await persons
            .OrderBy(p => p.Name)
            .ThenBy(p => p.BirthDate)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new PersonDto(
                p.Id,
                p.Name,
                p.BirthDate.Year,
                p.Roles
                    .OrderBy(r => r.Company!.Name)
                    .Select(r => new PersonRoleDto(r.Orgnr, r.Company!.Name, r.RoleType, r.Resigned))
                    .ToList()))
            .ToListAsync(ct);

        return TypedResults.Ok(new PageResult<PersonDto>(items, query.Page, query.PageSize, total));
    }
}