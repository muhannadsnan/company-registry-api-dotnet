using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;
using Practice3.Api.Data;
using Practice3.Api.Domain;

namespace Practice3.Api.Endpoints;

public static class CompanyEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/companies").RequireAuthorization(Scopes.Read);

        group.MapGet("/", Search);
        group.MapGet("/{orgnr}", GetByOrgnr)
            .AllowAnonymous() // company page is public, its roles are not
            .ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/{orgnr}/roles", GetRoles)
            .ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/{orgnr}/note", GetNote);
        group.MapPut("/{orgnr}/note", UpdateNote)
            .RequireAuthorization(Scopes.Import) // admin only: in this app, the import scope is the admin's
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<PageResult<CompanyDto>>> Search(
        [AsParameters] CompanySearchQuery query, AppDbContext db, CancellationToken ct)
    {
        IQueryable<Company> companies = db.Companies.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            companies = companies.Where(c => EF.Functions.ILike(c.Name, $"%{query.Name}%"));
        }
        if (!string.IsNullOrWhiteSpace(query.OrgForm))
        {
            var orgForm = query.OrgForm.Trim().ToUpperInvariant();
            companies = companies.Where(c => c.OrgForm == orgForm);
        }

        var total = await companies.CountAsync(ct);
        var items = await companies
            .OrderBy(c => c.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new CompanyDto(c.Orgnr, c.Name, c.OrgForm, c.RegistrationDate))
            .ToListAsync(ct);

        return TypedResults.Ok(new PageResult<CompanyDto>(items, query.Page, query.PageSize, total));
    }

    private static async Task<Results<Ok<CompanyDto>, NotFound, ProblemHttpResult>> GetByOrgnr(
        string orgnr, AppDbContext db, IMemoryCache cache, CancellationToken ct)
    {
        if (!Orgnr.IsValid(orgnr))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid organisation number",
                detail: "An organisation number is nine digits with a valid MOD11 check digit.");
        }

        // Cache-aside: look in memory first. On a miss, read the database and keep the company for
        // 2 hours, so the next requests for it don't touch the database at all.
        var key = $"company:{orgnr}";
        if (!cache.TryGetValue(key, out CompanyDto? company))
        {
            company = await db.Companies
                .AsNoTracking()
                .Where(c => c.Orgnr == orgnr)
                .Select(c => new CompanyDto(c.Orgnr, c.Name, c.OrgForm, c.RegistrationDate))
                .FirstOrDefaultAsync(ct);

            // "Not found" isn't cached: the next import may add the company.
            if (company is not null)
                cache.Set(key, company, TimeSpan.FromHours(2));
        }

        return company is null ? TypedResults.NotFound() : TypedResults.Ok(company);
    }

    private static async Task<Results<Ok<List<CompanyRoleDto>>, NotFound, ProblemHttpResult>> GetRoles(
        string orgnr, AppDbContext db, CancellationToken ct)
    {
        if (!Orgnr.IsValid(orgnr))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid organisation number",
                detail: "An organisation number is nine digits with a valid MOD11 check digit.");
        }

        // An empty list must mean "no roles", not "no such company".
        if (!await db.Companies.AnyAsync(c => c.Orgnr == orgnr, ct))
            return TypedResults.NotFound();

        // A projection: EF writes one SELECT with a LEFT JOIN to persons and reads only these columns.
        var roles = await db.Roles
            .Where(r => r.Orgnr == orgnr)
            .OrderBy(r => r.Resigned)
            .ThenBy(r => r.RoleType)
            .Select(r => new CompanyRoleDto(
                r.RoleType,
                r.Resigned,
                r.PersonId,
                r.Person != null ? r.Person.Name : null,
                r.Person != null ? r.Person.BirthDate.Year : null, // the year only, see CompanyRoleDto
                r.UnitOrgnr,
                r.UnitName))
            .ToListAsync(ct);

        return TypedResults.Ok(roles);
    }

    // Not part of the cached company above: a note must be seen as soon as it's saved.
    private static async Task<Results<Ok<CompanyNoteDto>, NotFound>> GetNote(
        string orgnr, AppDbContext db, CancellationToken ct)
    {
        var note = await db.Companies
            .AsNoTracking()
            .Where(c => c.Orgnr == orgnr)
            .Select(c => new CompanyNoteDto(c.Note, c.Version))
            .FirstOrDefaultAsync(ct);

        return note is null ? TypedResults.NotFound() : TypedResults.Ok(note);
    }

    private static async Task<Results<Ok<CompanyNoteDto>, NotFound>> UpdateNote(
        string orgnr, UpdateNoteRequest request, AppDbContext db, CancellationToken ct)
    {
        // Tracked (no AsNoTracking): EF sees the change and writes an UPDATE of the note column only.
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Orgnr == orgnr, ct);
        if (company is null)
            return TypedResults.NotFound();

        // Compare with the version the client read, not the one just loaded. If someone saved in between,
        // the row's xmin has moved on: the UPDATE changes 0 rows and EF throws DbUpdateConcurrencyException,
        // which ConcurrencyExceptionHandler turns into a 409.
        db.Entry(company).Property(c => c.Version).OriginalValue = request.Version;

        company.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        await db.SaveChangesAsync(ct);

        // EF reads the new xmin back after the UPDATE: the client can save again with it.
        return TypedResults.Ok(new CompanyNoteDto(company.Note, company.Version));
    }
}
