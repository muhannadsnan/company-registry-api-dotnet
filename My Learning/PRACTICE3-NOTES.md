# Practice3 notes: the API, a third time

The third rebuild, in `practice3/`. New in this round: **minimal APIs** instead of controllers, a
**`persons` table** derived from the roles, the queue behind an **`IImportQueue` interface** from the start,
then **RabbitMQ** (a consumer that acks after the work). Each step has a short spotlight (the one concept,
said the interview way), the code and a check list. The concepts are in [DOTNET-CONCEPTS.md](DOTNET-CONCEPTS.md)
("concept N"); the earlier rounds are in [PRACTICE2-NOTES.md](PRACTICE2-NOTES.md).

**Finished on 2026-12-02, after step 11.** Steps 12–14 were skipped: more than a mid-level intro needs. Each
skipped row says what to answer in an interview instead. Then an **extra round** (15–17) on mid-level
topics practice3 didn't have yet, all common interview questions: **finished on 2026-12-11**.

| Step | What | Status |
|---|---|---|
| 1 | Empty minimal API, a solution, a route group with hard-coded data, typed results, ProblemDetails 404s | ✅ |
| 2 | `Company` entity, `IEntityTypeConfiguration`, `AppDbContext`, first migration (db `practice3`) | ✅ |
| 3 | GET by orgnr and search with paging from the database: parameter binding, `[AsParameters]`, `AddValidation` | ✅ |
| 4 | MOD11 validation with xUnit tests; 400 vs 404; the OpenAPI crash fixed with `[property: …]` | ✅ |
| 5 | Typed Brreg client with resilience; an inline lambda test endpoint | ✅ |
| 6a | Importer: validate, then upsert page by page with change tracking; a temporary POST to run it | ✅ |
| 6b | `import_runs`, `IImportQueue` + in-memory queue, background worker, 202/409 endpoints | ✅ |
| 7a | `persons` and `roles` tables: relationships, a unique index, a check constraint | ✅ |
| 7b | The roles import: one Brreg call per company, a few at a time; find-or-create persons | ✅ |
| 7c | `GET /api/companies/{orgnr}/roles` and a person search with their companies | ✅ |
| 8a | `users` table, `JwtOptions` validated at startup, `TokenService`, `POST /api/auth/login` | ✅ |
| 8b | JWT validation, scope policies on the route groups, a fallback policy, 401 vs 403 | ✅ |
| 9a | The built-in W3C trace id in a response header and every log line; one log line per request | ✅ |
| 9b | The import run stores the request's `traceparent`; the worker continues the same trace | ✅ |
| 10a | Integration tests: `WebApplicationFactory` runs the API in memory on a Testcontainers Postgres | ✅ |
| 10b | A fake Brreg (`HttpMessageHandler`), so an import runs in a test without the network | ✅ |
| 10c | Auth tests (401 vs 403) and an import from POST to `Succeeded` | ✅ |
| 11a | `ImportRunProcessor`: one run, start to finish, called by any queue's consumer | ✅ |
| 11b | **RabbitMQ** publisher behind `IImportQueue`: one connection per app, a durable queue, a config switch | ✅ |
| 11c | **RabbitMQ** consumer: manual ack after the work, prefetch 1, no Abandoned marking (the queue survives a restart) | ✅ |
| 12 | RabbitMQ failure handling (retries, a dead-letter queue): **skipped**, more than a mid-level intro needs; what to say instead is in 11c, "Known gap" | ⏭️ |
| 13 | SQL Server as a second EF provider: **skipped**. Interview line: "EF Core has a provider per database; I used Postgres. For SQL Server I'd swap the package and `UseNpgsql` for `UseSqlServer`, and generate new migrations, because they're written for one database." | ⏭️ |
| 14 | Quality gates (git hooks with husky, CI as a required check): **skipped**. The main project's CI already builds and tests every push. Interview line: "CI builds and tests every push; as a required check, a red build can't be merged." | ⏭️ |
| 15 | **Global error handler**: an unexpected exception becomes a ProblemDetails 500 with the trace id, and no internals |✅ |
| 16 | **Caching**: a company read from memory instead of the database for 2 hours; "not found" isn't cached | ✅ |
| 17a | **Optimistic concurrency, the problem**: an admin note on a company (`GET`/`PUT …/note`); without a version, the last save wins silently | ✅ |
| 17b | **Optimistic concurrency, the fix**: the row's version (`xmin`) in the UPDATE's WHERE; a save based on an old read gets a 409 from an `IExceptionHandler` | ✅ |

---

## Step 1: an empty minimal API

**Spotlight: minimal APIs.** A minimal API maps each route to a function (`MapGet`) instead of a
controller method; the function's parameters come from the route, the query or DI. A **route group**
(`MapGroup("/api/companies")`) gives routes one prefix, and later one `RequireAuthorization()`.
**TypedResults** with `Results<Ok<T>, NotFound>` put every possible response in the return type: the
compiler checks it, and OpenAPI documents 200 and 404 without attributes.

```bash
cd practice3
dotnet new sln -n Practice3          # Practice3.slnx: an empty list of projects
dotnet new webapi -n Practice3.Api   # the project; minimal APIs are the template's default
dotnet sln add Practice3.Api         # writes <Project Path="Practice3.Api/Practice3.Api.csproj" /> into the list
```
Port **5030** in `Properties/launchSettings.json`. The solution matters from step 4, when the tests
project arrives: `dotnet build` and `dotnet test` in `practice3/` then cover both projects.

**`Endpoints/CompanyEndpoints.cs`:**
```csharp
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
```
**`Program.cs`:**
```csharp
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();   // the standard JSON error format (RFC 9110)

var app = builder.Build();

app.UseStatusCodePages();               // an error response with no body gets a ProblemDetails body
...
CompanyEndpoints.Map(app);
```

### Why it's built this way
- **`CompanyEndpoints.Map(app)`, a plain static method.** The common alternative is an extension method,
  `MapCompanyEndpoints(this IEndpointRouteBuilder app)`, called as `app.MapCompanyEndpoints()`. The `this`
  on the first parameter is all that makes it an extension; the compiler turns the call back into
  `CompanyEndpoints.MapCompanyEndpoints(app)`. It is visible only where its namespace has a `using`.
- **`TypedResults` vs controllers.** Controllers inherit `Ok()` and `NotFound()` from `ControllerBase` and
  return the loose `ActionResult<T>` (the 404 needs `[ProducesResponseType]` to reach OpenAPI). A minimal
  API class inherits nothing, so it calls `TypedResults.NotFound()`; `using static
  Microsoft.AspNetCore.Http.TypedResults;` would allow plain `NotFound()`. `Results.NotFound()` (no
  "Typed") returns a plain `IResult` that OpenAPI can't see.
- **Why not an anonymous object** (`new { status = "ok" }`)? It works and returns 200, but the status
  belongs in the HTTP status code, and a named type is a contract: OpenAPI documents it and the compiler
  finds every use when a field is renamed.
- **`UseStatusCodePages` + `AddProblemDetails`:** an unknown URL (`/companies`) and the endpoint's own
  `NotFound()` both answered 404 with an empty body; now both get
  `{"type":…,"title":"Not Found","status":404,"traceId":…}` as `application/problem+json`.
- **Formatting:** Prettier doesn't format C#. The C# extension formats on save (`[csharp]` in
  `.vscode/settings.json`, the same rules as `dotnet format`, which CI checks), and organises the usings.
  It fixes statements but not the indentation of items inside `[ … ]` or `{ … }` initializers.

### Creating objects, the styles
| Style | Example |
|---|---|
| Constructor, named arguments (`:` passes) | `new CompanyDto(Orgnr: "923609016", Name: "Equinor ASA", OrgForm: "ASA")` |
| `var` | `var c = new CompanyDto(...)`: the type from the right |
| Target-typed `new` | `CompanyDto c = new(...)`: the type from the left or the context (each `new(...)` in the list above) |
| Object initializer (`=` assigns) | `new Company { Orgnr = "…", Name = "…" }`, or `Company c = new() { … }`; needs settable properties |
| Collection expression | `List<CompanyDto> list = [a, b];` |
| `with` (records) | `company with { Name = "X" }`: a copy with a change |

A positional record like `CompanyDto` has only its constructor, so `new CompanyDto { Orgnr = … }` doesn't
compile. A record is PHP 8's constructor promotion; named arguments exist in both languages.

### Response types, controller vs minimal API
| Endpoint | Controller | Minimal API |
|---|---|---|
| 200 or 404 | `ActionResult<CompanyDto>` | `Results<Ok<CompanyDto>, NotFound>` |
| Always 200 | `ActionResult<PageResult<CompanyDto>>` | `Ok<PageResult<CompanyDto>>` |
| 202 or 409 | `IActionResult` | `Results<Accepted<ImportRunDto>, Conflict>` |
| 201 or 400 | `CreatedAtAction(...)` | `Results<Created<CompanyDto>, ValidationProblem>` |
| 204 or 404 | `IActionResult` | `Results<NoContent, NotFound>` |

### Checked
- `GET /api/companies` → both companies; `/api/companies/923609016` → 200; `/api/companies/1` → 404 with a
  ProblemDetails body; `/companies` → 404 with a ProblemDetails body; `/openapi/v1.json` lists 200 and 404.

### Mistakes
| Mistake | Lesson |
|---|---|
| `return app` without `;` | The build error points at the line after; read the line above too. |

## Step 2: entity, configuration class, DbContext, migration

**Spotlight: code-first migrations.** The C# classes are the source of truth for the schema.
`dotnet ef migrations add` compares the model with the last **snapshot** (`AppDbContextModelSnapshot.cs`)
and writes a migration with `Up` (apply) and `Down` (undo). `database update` runs the migrations that
haven't run and records each in `__EFMigrationsHistory`; that table is how every environment (laptop, CI,
production) knows what it already has. New this round: each entity's schema in its own
`IEntityTypeConfiguration<T>` class, picked up by `ApplyConfigurationsFromAssembly`.

**Packages** (in `Practice3.Api/`; the same versions as practice2, to match the repo's `dotnet-ef` 10.0.13):
```bash
dotnet add package Microsoft.EntityFrameworkCore --version 10.0.13
dotnet add package Microsoft.EntityFrameworkCore.Relational --version 10.0.13
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.13   # needed by dotnet ef
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.3   # the PostgreSQL provider
dotnet add package EFCore.NamingConventions --version 10.0.1                # snake_case names
```

**`Data/Company.cs`:** one class = one table, one property = one column.
```csharp
public class Company
{
    public required string Orgnr { get; set; }
    public required string Name { get; set; }
    public required string OrgForm { get; set; }
    public DateOnly? RegistrationDate { get; set; }
}
```

**`Data/Configurations/CompanyConfiguration.cs`:** the schema for one entity.
```csharp
public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> company)
    {
        company.HasKey(c => c.Orgnr);
        company.Property(c => c.Orgnr).HasMaxLength(9).IsFixedLength(); // char(9)
        company.Property(c => c.Name).HasMaxLength(500);
        company.Property(c => c.OrgForm).HasMaxLength(10);
    }
}
```

**`Data/AppDbContext.cs`:**
```csharp
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // finds every IEntityTypeConfiguration<T> in this project and applies it
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
```

**`Program.cs`** (scoped: one DbContext per request, concept 1):
```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Practice3"))
        .UseSnakeCaseNamingConvention());
```
**`appsettings.Development.json`:** `"ConnectionStrings": { "Practice3": "Host=localhost;Port=5433;Database=practice3;…" }`,
plus `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` under `LogLevel` to see the SQL.

```bash
dotnet ef migrations add InitialCreate -o Data/Migrations
dotnet ef database update
```

### Why it's built this way
- **A configuration class per entity:** in practice2 all the schema sat in `OnModelCreating`; with five
  tables that method gets long. `ApplyConfigurationsFromAssembly` scans the whole project for
  `IEntityTypeConfiguration<T>`, so the namespace doesn't matter to it (the typo `Confgurations` still worked).
- **The red `fail` on the first `database update`** is expected: EF connects, the database doesn't exist,
  so it runs `CREATE DATABASE practice3`, then the migration. psql said "database does not exist" before
  that for the same reason.
- **The lock lines:** EF takes an exclusive lock on `__EFMigrationsHistory`, so two instances starting at
  the same time can't run the same migration twice.

### Checked
- `\d companies`: `orgnr character(9)` primary key `pk_companies`, `name varchar(500)`, `org_form
  varchar(10)`, `registration_date date` nullable. Build: 0 warnings.

### Mistakes
| Mistake | Lesson |
|---|---|
| `namespace Practice3.Api.Data.Confgurations` | Compiles, and the scan still finds it; but a typo in a namespace spreads to every `using`. Keep namespace = folder path. |

## Step 3: read and search from the database

**Spotlight: parameter binding in minimal APIs.** A handler's parameters are filled by where they come
from: `orgnr` matches `{orgnr}` in the route; `AppDbContext db` is a registered service, so it comes from
**DI** (the minimal API version of a controller's constructor); `CancellationToken ct` is the request's
cancellation; `[AsParameters] CompanySearchQuery query` unpacks one object from the query string.
`builder.Services.AddValidation()` (new in .NET 10) makes minimal APIs check `[Range]` and friends and
answer 400, like `[ApiController]` does for controllers.

**Real data** (7,256 companies from practice2, run from the repo root):
```bash
docker compose exec -T db psql -U companies -d practice2 -c "\copy (SELECT orgnr, name, org_form, registration_date FROM companies) TO STDOUT" \
  | docker compose exec -T db psql -U companies -d practice3 -c "\copy companies FROM STDIN"
```

**Contracts:**
```csharp
public record CompanyDto(string Orgnr, string Name, string OrgForm, DateOnly? RegistrationDate);

public record CompanySearchQuery(
    string? Name,
    string? OrgForm,
    [Range(1, 1000)] int Page = 1,
    [Range(1, 100)] int PageSize = 20);

public record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
```

**`Endpoints/CompanyEndpoints.cs`:**
```csharp
group.MapGet("/", Search);
group.MapGet("/{orgnr}", GetByOrgnr);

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

private static async Task<Results<Ok<CompanyDto>, NotFound>> GetByOrgnr(
    string orgnr, AppDbContext db, CancellationToken ct)
{
    var company = await db.Companies
        .AsNoTracking()
        .Where(c => c.Orgnr == orgnr)
        .Select(c => new CompanyDto(c.Orgnr, c.Name, c.OrgForm, c.RegistrationDate))
        .FirstOrDefaultAsync(ct);

    return company is null ? TypedResults.NotFound() : TypedResults.Ok(company);
}
```
**`Program.cs`:** `builder.Services.AddValidation();` after `AddProblemDetails()`.

### Why it's built this way
- **`IQueryable` (concept 5):** each `if` adds a `WHERE` to SQL that hasn't run yet; `CountAsync` and
  `ToListAsync` run it. `OrderBy` before `Skip`, `Select` last. `EF.Functions.ILike` is PostgreSQL's
  case-insensitive `ILIKE`, sent as a parameter.
- **`async` wraps the return type:** `Task<Results<Ok<CompanyDto>, NotFound>>`.
- **An attribute does nothing by itself; something has to read it.** Without `AddValidation()`,
  `?pagesize=600` returned 600 rows: `[Range]` was only metadata. Controllers get the check from
  `[ApiController]`. The same idea applies to `[Required]` and `[Authorize]`.
- **`[AsParameters]` vs practice2's `[FromQuery]`:** a controller **binds an object** (MVC model binding;
  since .NET 5 it also calls a record's constructor, so this positional record works there too; tested).
  Minimal APIs can't bind a whole object from the query; `[AsParameters]` **unpacks** it, treating each
  constructor parameter as its own handler parameter (each could even be `[FromRoute]`, `[FromHeader]`
  or a service). The constructor defaults make `page` and `pageSize` optional; query names ignore case.
- **Positional record vs properties:** positional for data that travels (requests, responses: short and
  immutable); classes with `{ get; set; }` for things that change (EF entities).
- **Why `orgnr` is a string:** it's an identifier, not a quantity (no math): leading zeros would be lost
  (postal code `0155`), MOD11 works digit by digit, Brreg sends it as text, and `char(9)` documents
  "exactly 9". The trade-off: an `int` key is smaller (4 bytes). MySQL's `int(9)` was only a display
  width, never "9 digits".

### Checked
- `?name=bil&pageSize=2` → 2 items, `totalCount` 66, with `registrationDate`; `?name=bil&orgForm=as&page=2&pageSize=5`
  → 5 items; `?pagesize=600` → 400 `"PageSize must be between 1 and 100"`; `/912855414` → 200, `/123` → 404.

### Mistakes
| Mistake | Lesson |
|---|---|
| Forgot `AddValidation()`, so `?pagesize=600` returned 600 rows | Minimal APIs don't validate unless validation is registered. |
| `using Microsoft.AspNetCore.Mvc.RazorPages;` | An auto-import guessed Razor Pages' own `PageResult` before my file existed. Check what Tab adds. |
| File `PageRestult.cs` | The file name doesn't affect the build, but searching for it fails. Renamed. |

## Step 4: MOD11 validation, with xUnit tests

**Spotlight: unit tests on a pure function.** `Orgnr.IsValid` takes a string and returns a bool: no
database, no HTTP, no DI, so it can be tested in milliseconds with every edge case. The rule lives in
`Domain/`, apart from HTTP and EF; the endpoint only uses it. `[Theory]` + `[InlineData]` = one test per
row; `[Fact]` = one test, no input.

```bash
cd practice3
dotnet new xunit -n Practice3.Tests
dotnet sln add Practice3.Tests          # the solution now lists 2 projects
cd Practice3.Tests
dotnet add reference ../Practice3.Api   # project reference: the tests can use the API's classes
rm UnitTest1.cs
```

**`Practice3.Api/Domain/Orgnr.cs`** and **`Practice3.Tests/OrgnrTests.cs`:** the same code as practice2
step 5 (weights `3 2 7 6 5 4 3 2`; `11 − sum % 11`, 11 → 0, 10 → never valid; 3 valid rows, 6 invalid
rows each breaking one rule, and the check-digit-10 `[Fact]`). `dotnet test` → 10 passed.

**`CompanyEndpoints.cs`:**
```csharp
group.MapGet("/{orgnr}", GetByOrgnr)
    .ProducesProblem(StatusCodes.Status400BadRequest);

private static async Task<Results<Ok<CompanyDto>, NotFound, ProblemHttpResult>> GetByOrgnr(
    string orgnr, AppDbContext db, CancellationToken ct)
{
    if (!Orgnr.IsValid(orgnr))
    {
        return TypedResults.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid organisation number",
            detail: "An organisation number is nine digits with a valid MOD11 check digit.");
    }
    // ... the query as before
}
```

### Why it's built this way
- **400 vs 404:** before this step `123` went to the database and came back 404. Now it never reaches
  the database. 400 = "your input can never be right"; 404 = "valid, but we don't have it" (`923609016`).
- **`.ProducesProblem(400)`:** `Ok<T>` and `NotFound` describe themselves to OpenAPI, but a
  `ProblemHttpResult` can carry any status code, so the 400 has to be declared on the route.
- **The OpenAPI crash (a bug from step 3):** `/openapi/v1.json` returned 500, `InvalidCastException …
  ValidationAttribute`. On a positional record, `[Range]` lands on the **constructor parameter**; the
  validator reads it there fine (so `?pageSize=500` still gave 400), but the OpenAPI generator
  (10.0.15) crashes on it. Two readers, one attribute, one bug. Fix: `[property: Range(1, 100)] int
  PageSize = 20` puts it on the generated **property**. Rule: on a positional record, attributes that
  tools read from properties need `property:` (validation, and `[JsonPropertyName]` too).
- **Why not the `{ get; init; }` style instead?** With `[AsParameters]`, a non-nullable `int Page {
  get; init; } = 1` counts as required (missing `page` → 400). The constructor default `= 1` is a real
  optional default.

### Checked
- `dotnet test` → 10 passed. `/123` → 400 "Invalid organisation number"; `/912855414` → 200;
  `/923609016` → 404; `?pageSize=500` → 400; `/openapi/v1.json` → 200 with 200, 400 and 404 for `{orgnr}`.

### Mistakes
| Mistake | Lesson |
|---|---|
| (from step 3) never opened `/openapi/v1.json`, so a 500 there went unnoticed | Add the OpenAPI document to the check list of any step that changes a contract. |

## Step 5: a typed Brreg client, with resilience

**Spotlight: IHttpClientFactory and typed clients (concept 8).** `new HttpClient()` per call leaves each
closed socket in `TIME_WAIT` for minutes, so under load the ports run out (**socket exhaustion**); one
static client forever never notices a DNS change. `AddHttpClient<BrregClient>` pools the connection
handlers and recycles them every few minutes, and as a **typed client** `BrregClient` receives a
configured `HttpClient` (base address, User-Agent) through DI. `.AddStandardResilienceHandler()` adds
retries with growing waits (5xx, 429, timeouts), timeouts and a circuit breaker.

```bash
dotnet add package Microsoft.Extensions.Http.Resilience --version 10.11.0
```

**`Brreg/BrregModels.cs`:** records shaped like Brreg's JSON; only the fields we use are read.
```csharp
public record BrregPage([property: JsonPropertyName("_embedded")] BrregEmbedded? Embedded,
    BrregPageInfo Page);

public record BrregEmbedded(IReadOnlyList<BrregEnhet> Enheter);

public record BrregPageInfo(int Size, int TotalElements, int TotalPages, int Number);

public record BrregEnhet(string? Organisasjonsnummer, string? Navn,
    BrregOrgForm? Organisasjonsform, DateOnly? RegistreringsdatoEnhetsregisteret);

public record BrregOrgForm(string? Kode);
```

**`Brreg/BrregClient.cs`:**
```csharp
public class BrregClient(HttpClient http)
{
    public async Task<BrregPage> GetPageAsync(int page, int size, CancellationToken ct)
    {
        // Horten (3901) and Tønsberg (3905), AS and ASA.
        var url = $"enhetsregisteret/api/enheter?page={page}&size={size}&kommunenummer=3901,3905&organisasjonsform=AS,ASA";

        return await http.GetFromJsonAsync<BrregPage>(url, ct)
            ?? throw new InvalidOperationException($"Brreg returned an empty body for page {page}.");
    }
}
```

**`Program.cs`:**
```csharp
builder.Services.AddHttpClient<BrregClient>(http =>
    {
        http.BaseAddress = new Uri("https://data.brreg.no/"); // the trailing / matters
        http.DefaultRequestHeaders.UserAgent.ParseAdd("practice3-api/1.0");
    })
    .AddStandardResilienceHandler();

// Temporary: see Brreg's data through our client. Removed in step 6.
app.MapGet("/api/brreg-test", (BrregClient brreg, CancellationToken ct, int page = 0, int size = 3)
    => brreg.GetPageAsync(page, size, ct));
```

### Why it's built this way
- **`Brreg/`, not `Data/`:** `Data/` is our database, `Contracts/` is our API's shape, `Brreg/` is the
  outside world's contract. Three folders, three owners.
- **Names match case-insensitively** (`navn` → `Navn`); only `_embedded` needs `[JsonPropertyName]`, with
  `property:` (the step 4 rule). Everything is `?`: someone else's data, expect gaps.
- **The inline lambda** is a minimal API in its purest form: `brreg` from DI, `ct` from the request,
  `page` and `size` from the query. Parameters with defaults go last.
- **`GetFromJsonAsync<T>`** = GET + status check + deserialise.

### Checked
- `/api/brreg-test` → 3 companies, `totalElements` 7194; `?page=1&size=2` → 2 other companies; OpenAPI 200.

### Mistakes
| Mistake | Lesson |
|---|---|
| Forgot `dotnet add package …Resilience` | An extension method from a package doesn't exist until the package is referenced. |
| `redcord` | The type was never created, so the error also showed up where `BrregEmbedded` was used. Fix the first error first. |
| `TotalElement` (Brreg sends `totalElements`) → `0` | The JSON deserializer silently skips names that don't match and leaves the default. When a value looks wrong, compare the property name with the raw JSON. |

## Step 6a: the importer: validate, then upsert page by page

**Spotlight: EF change tracking (concept 4).** When EF **loads** an entity it keeps a **snapshot** of its
values. After you set properties, EF compares them with the snapshot: the entity becomes `Modified`
**only if a value really changed**; setting the same name again leaves it `Unchanged`. `SaveChangesAsync`
writes only the changed rows, in **one transaction**, and `ChangeTracker.Clear()` then forgets every
tracked object, so memory stays flat across 15 pages. That's how the importer counts updated vs unchanged
without comparing anything itself.

**`Import/CompanyImporter.cs`** (the shape; full code in the file):
```csharp
public record ImportSummary(int Read, int Inserted, int Updated, int Unchanged, int Rejected);

public class CompanyImporter(AppDbContext db, BrregClient brreg, ILogger<CompanyImporter> logger)
{
    private const int PageSize = 500;

    public async Task<ImportSummary> RunAsync(CancellationToken ct)
    {
        for (var page = 0; ; page++)
        {
            if ((page + 1) * PageSize > 10_000) break;      // Brreg refuses to page past 10,000 rows
            var result = await brreg.GetPageAsync(page, PageSize, ct);

            // 1. Validate: Orgnr.IsValid, a name, an org form. The rest is rejected and logged.
            // 2. One query for the rows that already exist:
            var existing = await db.Companies
                .Where(c => orgNumbers.Contains(c.Orgnr))   // SQL: WHERE orgnr = ANY(@numbers)
                .ToDictionaryAsync(c => c.Orgnr, ct);
            // 3. Upsert: TryGetValue → set properties, then
            //    db.Entry(company).State == EntityState.Modified ? updated++ : unchanged++;
            //    otherwise db.Companies.Add(new Company { ... }); inserted++;
            // (end of foreach)

            // 4. Once per page, after the foreach:
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
            if (page + 1 >= result.Page.TotalPages) break;
        }
        return new ImportSummary(read, inserted, updated, unchanged, rejected);   // after the for
    }
}
```

**`Program.cs`:**
```csharp
builder.Services.AddScoped<CompanyImporter>();   // scoped, because it uses the scoped AppDbContext

// Temporary: run the import inside the request. Step 6b moves it to a background worker.
app.MapPost("/api/import-test", (CompanyImporter importer, CancellationToken ct)
    => importer.RunAsync(ct));
```

### Why it's built this way
- **Validate before the database:** bad rows are counted and logged, never half-saved.
- **One SELECT per page**, not one per row: 15 queries instead of 7,194.
- **Save per page:** one transaction per page; a crash on page 9 keeps pages 1–8.
- **Idempotent:** a second run changes nothing, so the import is safe to repeat.
- **POST, not GET:** a GET must never change data (browsers prefetch, crawlers follow, refresh repeats it).
- **`TryGetValue(key, out var company)`** = "does the key exist, and give me the value" in one call.
- **`!` (null-forgiving)** tells the compiler "I checked this"; safe here because only validated rows get that far.
- **Rows that are gone from Brreg are not deleted.** The table has 7,270 rows, Brreg returns 7,194. An
  upsert only knows what it saw. Deleting needs a decision (moved municipality? dissolved?), e.g. a
  `last_seen_at` column and a soft delete for rows not seen in a full run.

### Checked
- Build 0 warnings, `dotnet format --verify-no-changes` clean.
- `POST /api/import-test` (about 4 s) → `{"read":7194,"inserted":0,"updated":0,"unchanged":7194,"rejected":0}`.
- A second run → the same: idempotent.

### Mistakes
| Mistake | Lesson |
|---|---|
| Save/Clear/break inside the `foreach`, `return` inside the `for` → CS0161 + "unreachable code" | Check where each block closes. Had it compiled: `SaveChanges` per row, and `Clear()` after the first row detaches the loaded companies, so later changes are `Detached`, counted "unchanged" and **silently lost**. |
| `MapGet` for an endpoint that writes | Writes are POST (or PUT/PATCH/DELETE). |
| `ImportSummery`, a stray `using System.Formats.Asn1;` | Rename with F2; a wrong auto-import isn't removed while the file has errors. |

## Step 6b: the import as a background job

**Spotlight: BackgroundService and a scope per run (concept 1, DI lifetimes).** A `BackgroundService`
(`AddHostedService`) lives as long as the app, so it's effectively a singleton. `AppDbContext` is scoped:
short-lived and not thread-safe. Putting it into the worker's constructor makes a **captive dependency**
(one DbContext for the whole lifetime of the app), and ASP.NET refuses to start in Development when it sees
one. So the worker takes `IServiceScopeFactory` and creates **one scope per run**: a fresh DbContext and
importer, disposed when the run ends. Interview line: "a long-lived service creates short-lived scopes".

**202 Accepted** = "I've taken the job, it isn't done yet". The `Location` header points to its status
(`GET /api/imports/1`): the async request-reply pattern. Same picture as PHP's jobs table + cron worker,
but the worker runs inside the app and waits on a queue.

**Files:**
- `Data/ImportRun.cs`: `enum ImportStatus` (Queued, Running, Succeeded, Failed, Abandoned) and the entity
  with counts, `Error`, and `static readonly ImportStatus[] ActiveStatuses = [Queued, Running]`.
  `ActiveStatuses.Contains(r.Status)` becomes `WHERE status IN ('Queued', 'Running')`; a static field
  isn't a column.
- `Data/Configurations/ImportRunConfiguration.cs`: `Status` stored as text: `HasConversion<string>().HasMaxLength(20)`.
- `AppDbContext`: `DbSet<ImportRun> ImportRuns`. Migration `Imports`.
- `Import/IImportQueue.cs`: `ValueTask EnqueueAsync(long runId, CancellationToken ct)`.
- `Import/InMemoryImportQueue.cs`: a `Channel<long>`; `EnqueueAsync` writes, `ReadAllAsync` reads.
- `Import/ImportWorker.cs`: marks unfinished runs Abandoned on startup (one `ExecuteUpdateAsync`), then
  `await foreach` over the queue: scope → Running → `importer.RunAsync` in try/catch → `Attach(run)` →
  Succeeded/Failed + counts → `SaveChangesAsync(CancellationToken.None)`.
- `Contracts/ImportRunDto.cs`, `Endpoints/ImportEndpoints.cs`: `POST /api/imports` → 202 or 409,
  `GET /api/imports/{id:long}` → 200/404, `GET /api/imports` → the newest 20.

**`Program.cs`:**
```csharp
// One queue instance, reachable by two types: the endpoint writes through the interface,
// the worker reads from the class.
builder.Services.AddSingleton<InMemoryImportQueue>();
builder.Services.AddSingleton<IImportQueue>(sp => sp.GetRequiredService<InMemoryImportQueue>());
builder.Services.AddHostedService<ImportWorker>();
...
ImportEndpoints.Map(app);   // the temporary import-test endpoint is gone
```

### Why it's built this way
- **Two registrations, one instance:** `AddSingleton<IImportQueue, InMemoryImportQueue>()` would register
  an instance for the interface only; the worker asks for the class and would get a second queue. The
  endpoint would write to queue A while the worker waited on queue B forever.
- **The interface** is there for step 11 (RabbitMQ implements it) and as a test seam (a fake that records
  ids). It forces the public method signatures, not the inside of the class. With one implementation it
  adds nothing yet. Interview line: "an interface when there's a second implementation or a test seam,
  not by default".
- **The endpoint takes the interface, the worker the class:** the endpoint can only enqueue; reading is
  specific to the in-memory queue (RabbitMQ gets its own consumer).
- **One file per public type:** a convention, not a rule. You find a type by its file name, and git
  history stays per class. The folder `Import/` says they belong together.
- **Save before enqueue:** the worker looks the run up by its id.
- **Abandoned on startup:** the in-memory queue is empty after a restart, so a Queued/Running row would
  block every new import with 409.
- **`Attach(run)`:** the importer's `Clear()` also detached `run` (the 6a lesson, from the other side).
- **`CancellationToken.None` for the last save:** record the result even while the app is stopping.
- **`{id:long}`** is a route constraint: `/api/imports/abc` → 404, not a binding error. **`AsNoTracking()`**
  for read-only queries: no snapshot.
- **`ValueTask`** = a struct version of `Task`, no heap object when the work finishes at once.
  `Channel.WriteAsync` returns one, so we pass it through. Await it exactly once.
- **Known gap:** two POSTs at the same moment can both pass the 409 check. That's harmless here: the
  worker runs them one after the other, and the import is idempotent.

### Checked
- Build 0 warnings, `dotnet format` clean, 10 tests pass.
- On a scratch database: POST → `202` + `Location: /api/imports/1`; a second POST → 409; run 1 →
  Succeeded, read 7194; `/999` → 404; `/api/import-test` → 404; OpenAPI 200.
- POST, hard-stop the app, start it: `Marked 1 unfinished import run(s) as Abandoned`, the run shows
  Abandoned, and a new POST → 202.

### Mistakes
| Mistake | Lesson |
|---|---|
| `ImportEndpoints.Map(app);` missing in Program.cs | A minimal API endpoint exists only once something maps it. Every endpoint class needs its `Map` call. |
| The migration was made while the property was `FinishAt`, then renamed to `FinishedAt` → "pending model changes" | Run `migrations add` after the entity is final. If it isn't committed yet: `database update InitialCreate`, `migrations remove`, `migrations add` again. Once it's shared, add a new migration instead. |

## Step 7a: the `persons` and `roles` tables

**Spotlight: relationships and rules in the database.** Practice2 copied the person's name into every role
row. Now a person is **one row** in `persons`, and a role **points to it** (`person_id`). A role has
**foreign key properties** (`Orgnr`, `PersonId`) and **navigation properties** (`Company`, `Person`): object
references EF fills from those keys. Three rules live **in the database**, not only in the code: a
**unique index** (one person per name + birth date), a **check constraint** (the holder is a person *or* a
unit), and **delete behaviour** (a company's roles go with it; a person who still has roles can't be
deleted). Interview line: "the code can have a bug, or there can be a second writer; the database is the
last guard".

**`Data/Person.cs`** and **`Data/Role.cs`:**
```csharp
public class Person
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public DateOnly BirthDate { get; set; }
    public List<Role> Roles { get; set; } = [];
}

public class Role
{
    public long Id { get; set; }
    public required string Orgnr { get; set; }
    public required string RoleType { get; set; }   // DAGL, LEDE, MEDL, REVI …
    public bool Resigned { get; set; }

    // The holder is either a person or another unit (an auditing firm, a parent company), never both.
    public long? PersonId { get; set; }
    public Person? Person { get; set; }
    public string? UnitOrgnr { get; set; }
    public string? UnitName { get; set; }
    public Company? Company { get; set; }
}
```
`Company` got `public List<Role> Roles { get; set; } = [];`.

**The relationships**, each configured once, from one side:
```csharp
// CompanyConfiguration: many roles per company. Required FK → cascade delete by default.
company.HasMany(c => c.Roles)
    .WithOne(r => r.Company)
    .HasForeignKey(r => r.Orgnr);

// RoleConfiguration: many roles per person; a person with roles can't be deleted.
role.HasOne(r => r.Person)
    .WithMany(p => p.Roles)
    .HasForeignKey(r => r.PersonId)
    .OnDelete(DeleteBehavior.Restrict);

// "Exactly one of the two is empty" (XOR). Raw SQL, so column names.
role.ToTable(t => t.HasCheckConstraint("ck_roles_person_or_unit",
    "(person_id IS NULL) <> (unit_orgnr IS NULL)"));
role.HasIndex(r => r.RoleType);

// PersonConfiguration
person.HasIndex(p => new { p.Name, p.BirthDate }).IsUnique();
```
Migration `RolesAndPersons`; `dotnet ef migrations script Imports RolesAndPersons` shows the SQL first.

### Why it's built this way
- **`roles` is the m-m between persons and companies**: a junction (pivot) table with its own columns
  (`role_type`, `resigned`). Company → roles 1-m, person → roles 1-m. Company + holder + role type
  identifies one role; `Id` is just a short handle.
- **Surrogate key + unique index**, not a composite key of name + birth date, and not a combined string id:
  every role would carry the person's name as its FK again, and the key would change when a name is
  corrected. Rule: a key must never change. `orgnr` stays the companies' key because the state assigns it
  and it never changes.
- **Name + full birth date** identify a person (the fødselsnummer isn't public). The birth year alone
  would merge two "Ole Hansen, 1970". In 7c the API shows the full date too (a choice; showing only
  the year would be data minimisation).
- **`HasOne` / `WithMany`** read as "this side has one of that, the other side has many of this". An empty
  `WithMany()` means "no list property on that side", not "no roles". One relationship = one
  configuration, from either side; the usual convention is the side with the FK, but keep it in one place.
- **FK property + navigation, both:** the FK for writing and filtering (`Orgnr = orgnr`), the navigation
  for reading. Without the FK, EF makes a shadow property; inserts then need a `Company` object, and
  reading the key needs `EF.Property<string>(r, "Orgnr")`.
- **`UnitOrgnr` is plain data, not a navigation:** the unit (an Oslo auditing firm) usually isn't in our table.
- **No unique index on roles** (yet): unit holders have `person_id` NULL, and NULLs don't collide; 7b
  replaces a company's roles as a whole anyway.

### Checked
- The migration SQL: both tables, `ck_roles_person_or_unit`, FKs with `CASCADE` and `RESTRICT`, the unique index.
- In psql, inside a transaction that was rolled back: a duplicate person, a role with neither holder, a
  role with both, and deleting a person who has a role were all refused; a valid role was accepted.
  0 test rows left.
- Build 0 warnings, `dotnet format` clean, `/api/companies` still 200.

### Mistakes
| Mistake | Lesson |
|---|---|
| `HasMany(…).HasForeignKey(…)` without `WithOne` (in the question) | After `HasMany`, EF needs the other end first: `HasMany(c => c.Roles).WithOne(r => r.Company).HasForeignKey(…)`. |
| `company.HasMany(r => r.Roles)` without `Roles` on `Company` | The configuration links properties; it doesn't create them. Add the list to the class. |

## Step 7b: the roles import

**Spotlight: concurrency with `Task.WhenAll`, and an explicit transaction.** Brreg has one roles URL per
company: 7,196 calls. `GetRolesAsync(orgnr)` **without `await`** starts the call and returns a `Task` (a
promise of the result); start 5, then `await Task.WhenAll(...)` waits for all of them. Five calls run at
once and the code stays simple (5, not 500: be polite to Brreg). Roles have no id in Brreg to upsert on,
so a company's roles are **replaced**: delete, then insert. `ExecuteDeleteAsync` runs at once, outside
`SaveChanges`; without `BeginTransactionAsync` + `CommitAsync`, a crash between the two would leave the
company with no roles.

**Brreg:** `BrregRoles` → `Rollegrupper` → `Roller` → `BrregRole(Type, Person, Enhet, Avregistrert)`, a
subset of the JSON (`rekkefolge`, `valgtAv`, `beskrivelse`, `erDoed` are skipped). `GetRolesAsync` uses
`GetAsync` so it can treat 404 as "no roles", then `ReadFromJsonAsync` and `SelectMany` to flatten the groups.

**`Import/RoleImporter.cs`** (the shape; full code in the file):
```csharp
foreach (var chunk in allOrgnrs.Chunk(ChunkSize))   // array_chunk
{
    // 1. Five calls at the same time
    var calls = chunk.ToDictionary(orgnr => orgnr, orgnr => brreg.GetRolesAsync(orgnr, ct));
    await Task.WhenAll(calls.Values);

    // 2. The chunk's existing persons, one query, keyed by a tuple
    var persons = await db.Persons.Where(p => names.Contains(p.Name))
        .ToDictionaryAsync(p => (p.Name, p.BirthDate), ct);

    // 3. Map: a unit → UnitOrgnr/UnitName; a person → find or create, then
    role.Person = person;   // a new person has no Id yet: EF inserts it first and fills person_id
    // no type, a bostyrer, or no birth date → skipped

    // 4. Replace the chunk's roles, all or nothing
    await using var transaction = await db.Database.BeginTransactionAsync(ct);
    await db.Roles.Where(r => chunk.Contains(r.Orgnr)).ExecuteDeleteAsync(ct);
    db.Roles.AddRange(newRoles);
    await db.SaveChangesAsync(ct);
    await transaction.CommitAsync(ct);
    db.ChangeTracker.Clear();
}
// Persons with no roles left: DELETE … WHERE NOT EXISTS
await db.Persons.Where(p => !p.Roles.Any()).ExecuteDeleteAsync(ct);
```
The worker runs it after the company import (roles need the companies), and `import_runs` got
`roles_saved` (migration `ImportRunRolesSaved`); `RoleImporter` is registered scoped.

### Why it's built this way
- **The navigation on insert:** 7a's `Role.Person` pays off. `db.Persons.Add` is never called; EF finds
  the new `Person` on the role and inserts the whole graph in the right order.
- **One `Person` object per key, also inside a chunk:** the dictionary gets the new person straight away,
  so someone in two companies of the same chunk isn't created twice (the unique index would refuse it).
- **The tuple `(Name, BirthDate)`** as a dictionary key = two values as one key, typed (PHP: `"$name|$date"`).
- **`.OfType<string>()`** drops nulls and turns `string?` into `string`.
- **`!p.Roles.Any()`** uses `Person.Roles` inside a query → `WHERE NOT EXISTS (SELECT 1 FROM roles …)`.
- **Skipped:** roles with no type, a bostyrer (no person, no unit), a person without a birth date; the
  check constraint from 7a would refuse a role with neither holder anyway.

### Checked
- Build 0 warnings, `dotnet format` clean, 10 tests pass.
- Your run 5: Succeeded in 72 s, `rolesSaved` 26,418; the tables have 26,418 roles and 8,918 persons;
  the busiest person has 45 roles (one `persons` row).
- Run 6: the same counts; 0 duplicate (name, birth date) pairs. Run 4 Abandoned by a restart mid-run.
- Scratch copy from an empty database: 65 s for companies + roles, a second run identical.

### Mistakes
None in the code. Tidied: extra blank lines and a leftover `// new` comment.

## Step 7c: a company's roles, and a person search

**Spotlight: projection with `Select`, and N+1.** `Include(r => r.Person)` loads whole entities, and
you map them in C#. A **projection** (`.Select(r => new Dto(...))`) lets EF write SQL that reads only
those columns, with the JOIN done in the database. **N+1** is the classic ORM trap: 1 query for 20
persons, then 1 query per person for their roles = 21 queries. The nested `p.Roles.Select(...)` inside
the outer `Select` is still **one** query: the page of persons as a subquery (`LIMIT/OFFSET`), with
roles and companies LEFT JOINed. Interview line: "project to DTOs in the query; let the database join;
watch for N+1".

**New:** `Contracts/RoleDto.cs` (`CompanyRoleDto`, `PersonDto`, `PersonRoleDto`),
`Contracts/PersonSearchQuery.cs`, `GET /api/companies/{orgnr}/roles` in `CompanyEndpoints`,
`Endpoints/PersonEndpoints.cs` with `GET /api/persons?name=…`, and `PersonEndpoints.Map(app)`.

```csharp
// A company's roles: roles LEFT JOIN persons
.Select(r => new CompanyRoleDto(r.RoleType, r.Resigned, r.PersonId,
    r.Person != null ? r.Person.Name : null,
    r.Person != null ? r.Person.BirthDate : null,   // DateOnly? : a unit's role has no person
    r.UnitOrgnr, r.UnitName))

// Persons with their companies: one query, no N+1
.Select(p => new PersonDto(p.Id, p.Name, p.BirthDate,
    p.Roles.OrderBy(r => r.Company!.Name)
        .Select(r => new PersonRoleDto(r.Orgnr, r.Company!.Name, r.RoleType, r.Resigned))
        .ToList()))
```

### Why it's built this way
- **The 404 check before the roles query:** an empty list must mean "no roles", not "no such company".
- **`r.Person != null ? … : null`:** a unit's role has no person, so the LEFT JOIN gives NULL. The
  check makes the value a `DateOnly?`, so the DTO field is nullable.
- **The full birth date in both DTOs (your choice):** consistent, and it's what Brreg publishes. The
  alternative is data minimisation: show only the year (`BirthDate.Year` → `date_part('year', …)` in
  SQL), since the person's `id` already tells two "Ole Hansen" apart. Interview line: "we store the full
  date for identity; whether to expose it is a privacy decision, not a technical one"
- **`Name` required, min 2 letters:** a search can't list every person. A missing non-nullable string
  with `[AsParameters]` → 400 "Required parameter" (`BadHttpRequestException`); `name=a` → 400 from
  `AddValidation`.
- **`ThenBy(p => p.BirthDate)`:** a stable order when two persons share a name, so paging doesn't skip
  or repeat anyone.

### Checked
- Build 0 errors, `dotnet format` clean, 10 tests pass.
- `/api/companies/912855414/roles`: a LEDE person with `birthDate` 1971-11-24 and a REGN unit
  (879906792, `birthDate` null).
  `/123/roles` → 400, `/923609016/roles` → 404.
- `/api/persons?name=hansen&pageSize=2`: `totalCount` 220, each person with roles and company names.
  No `name`, `name=a` and `pageSize=500` → 400. OpenAPI 200.
- The log: the person search is one SELECT (`LIMIT … LEFT JOIN (roles INNER JOIN companies)`) plus
  the COUNT.

### Mistakes
- `CompanyRoleDto` returned the full date while `PersonDto` and the comment said the year. Made it
  consistent: the full `DateOnly` birth date in both DTOs, and the comment updated.

## Step 8a: users, login, and the JWT

**Spotlight: a password is hashed; a JWT is signed.** A hash can't be reversed: login hashes what the
user typed with the salt stored inside the hash, and compares. `PasswordHasher` is PBKDF2, salted and slow
on purpose (PHP's `password_hash` / `password_verify`). A JWT is **signed, not encrypted**: anyone can read
the payload (base64url); the key gives integrity, so nobody without it can change or create a token. So no
secrets in the claims, and since the API checks a token without the database, it can't be revoked before
`exp`: keep it short-lived. (The long version is in practice2 steps 10–11c.)

**New:** `Data/User.cs` + `UserConfiguration` (unique `username` varchar(50), `scopes` varchar(200),
`password_hash` text), migration `Users`; `Auth/JwtOptions.cs` validated at startup, the key in
user-secrets; `Auth/TokenService.cs`; `Contracts/AuthDtos.cs`; `Endpoints/AuthEndpoints.cs` with
`POST /api/auth/login`. Package `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15.

```csharp
private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> Login(
    LoginRequest request, AppDbContext db, IPasswordHasher<User> hasher, TokenService tokens,
    CancellationToken ct)
```

### Why it's built this way
- **Where each parameter comes from:** `LoginRequest` is a complex type on a POST, so it's read from the
  JSON body (no `[FromBody]` needed). It's a DTO with the username and password, **not** the `User`
  entity; the `User` is looked up from the database. `AppDbContext`, `IPasswordHasher<User>` and
  `TokenService` are registered services, so they come from DI. `CancellationToken` is special: the
  request's abort signal. Method injection per endpoint, instead of a controller's constructor.
- **The same 401 for an unknown user and a wrong password:** no user enumeration.
- **`== Failed`, not `!= Success`:** `SuccessRehashNeeded` also means the password was right.
- **`ValidateOnStart`:** a missing or short key stops the app at boot (exit 134), not at the first login.
- **Singletons:** `TokenService` and the hasher keep no per-request state and take only singletons.
- **`traceId` in the 401:** ASP.NET's ProblemDetails adds the request's built-in W3C trace id
  (`00-<trace id>-<span id>-00`, the `traceparent` format). It's per request and only in error bodies;
  step 9 puts an id in every response and every log line, and carries it into the background worker.

### Checked
- Build 0 errors, `dotnet format` clean, 10 tests pass.
- `\d users`: bigint id, varchar(50) username, text password_hash, unique `ix_users_username`; `admin`
  and `reader` with 84-character PBKDF2 hashes.
- Wrong password and unknown user → the same 401; `{}` and empty strings → 400 with both fields
  required; `"  ADMIN "` → 200 as `admin` with both scopes. Companies still 200 without a token (until 8b).
- A scratch copy with the key blanked (`Jwt__SigningKey=`) → `OptionsValidationException`, exit 134.

### Mistakes
- `"LifeøtimeMinutes"` in appsettings.json. **Binding silently ignores an unknown key**, so it ran on the
  default 120 and nothing complained. Fixed. (A stricter option exists:
  `.Bind(section, o => o.ErrorOnUnknownConfiguration = true)`.)

## Step 8b: the API checks the token

**Spotlight: authentication vs authorisation, and secure by default.** **Authentication** = who are you?
`UseAuthentication` reads the Bearer token and checks signature, issuer, audience and expiry; no valid
token → **401**. **Authorisation** = may you? `UseAuthorization` checks the endpoint's policy; a valid
token without the scope → **403**. In minimal APIs the policy goes on the **route group**
(`MapGroup("/api/imports").RequireAuthorization(Scopes.Import)`), so no route in it can be forgotten; an
endpoint's `AllowAnonymous()` beats its group's policy. **The fallback policy** covers every endpoint that
names no policy: it requires a login, so a forgotten endpoint is closed, not open. Interview line:
"JwtBearer validates the token; scope policies on the route groups give 401 without a valid token and 403
without the scope; a fallback makes every endpoint require a login unless it's marked anonymous."

**New:** `Auth/Scopes.cs` (the two scope names as constants, also the policy names); in `Program.cs`
`AddAuthentication().AddJwtBearer()` + `JwtBearerOptions` from 8a's `JwtOptions`, `AddAuthorizationBuilder()`
with the fallback and a policy per scope, `UseAuthentication()` + `UseAuthorization()` after
`UseStatusCodePages()`, `MapOpenApi().AllowAnonymous()`.

| Group | Policy |
|---|---|
| `/api/companies` | `companies.read`; `GET /{orgnr}` `AllowAnonymous()` (the company page is public) |
| `/api/persons` | `companies.read` |
| `/api/imports` | `companies.import` |
| `/api/auth` | `AllowAnonymous()`: you can't need a token to get a token |

### Why it's built this way
- **`Configure<IOptions<JwtOptions>>`:** the bearer options get 8a's validated settings when they're
  built, late, so step 10's tests can swap in their own key. The same key signs and checks (HMAC).
- **`MapInboundClaims = false`:** keeps `sub`, `name`, `scope` instead of .NET's long claim URIs.
- **`UseStatusCodePages` first:** the empty 401/403 from auth get a ProblemDetails body.
- **The fallback is not a scope check.** It only requires *a* login; each group still names its scope.

### Checked
On a scratch copy (scratch database, temporary users incl. one with **no scopes**, all dropped):

| | none | no scope | reader | admin |
|---|---|---|---|---|
| `/api/companies?pageSize=1` | 401 | 403 | 200 | 200 |
| `/api/companies/912855414` | 200 | 200 | 200 | 200 |
| `/api/companies/912855414/roles` | 401 | 403 | 200 | 200 |
| `/api/persons?name=ha` | 401 | 403 | 200 | 200 |
| `/api/imports` | 401 | 403 | 403 | 200 |
| `POST /api/imports` | 401 | | 403 | |
| `/openapi/v1.json` | 200 | 200 | 200 | 200 |

Login `{}` → 400 (still open); a changed token → 401 with `WWW-Authenticate: Bearer error="invalid_token"`;
401/403 bodies are ProblemDetails. Build 0 errors, `dotnet format` clean, 10 tests pass.

### Mistakes
- **`.RequireAuthorization(Scopes.Read)` missing on the companies group.** The no-token / reader / admin
  table still looked right, because the fallback gave 401 without a token. Only a user with **no scopes**
  showed it: 200 on the company search and roles. That's the fallback's limit: it catches anonymous
  callers, not a missing scope. Added (plus the `using`).
- Tidied: two double blank lines in `Program.cs`, comments on the two `Use…` lines.

## Step 9a: one trace id per request, in the header and the logs

**Spotlight: W3C trace context, and log scopes.** ASP.NET already starts an **Activity** per request with
a **trace id** (the `traceId` in a ProblemDetails body). If the caller sends a `traceparent` header
(`00-<trace id>-<span id>-01`), ASP.NET **continues** that trace instead of starting a new one: the W3C
standard behind OpenTelemetry and Azure Application Insights. The logger puts `TraceId` in each line's
**scope**; `IncludeScopes` shows it, so every line of a request, the EF SQL too, carries the id. In
production the logs are **JSON**, so `TraceId`, `Path`, `StatusCode` are fields a log tool can filter on:
that's "structured logs". Interview line: "I don't invent a correlation id; I use the W3C trace id
ASP.NET already creates, return it in a header and log it as a field; a caller's `traceparent` is continued."

```csharp
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode | HttpLoggingFields.Duration;
    options.CombineLogs = true;   // request + response = one entry
});
...
var app = builder.Build();
app.Use(async (context, next) =>   // inline middleware, first, so 401s get the header too
{
    context.Response.Headers["X-Trace-Id"] = Activity.Current?.TraceId.ToString();
    await next();
});
app.UseHttpLogging();
```
`appsettings.json`: `"Microsoft.AspNetCore.HttpLogging": "Information"`, and `Console` with
`"FormatterName": "json"` + `IncludeScopes`; `appsettings.Development.json`: `"simple"` + `IncludeScopes`.

### Why it's built this way
- **"The most specific category wins":** a log category is a dotted name, usually the class
  (`Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware`). The rule with the **longest matching
  prefix** sets its minimum level: `Microsoft.AspNetCore.HttpLogging` beats `Microsoft.AspNetCore`.
  "Specific" is about the name, not the level: the longer rule wins whether it allows more (Information)
  or less (Error). Like nginx's longest `location` prefix.
- **No query string in the request line:** `?name=hansen` is a person search. EF logs parameters as `?`
  too (sensitive data logging is off), so the name never reaches the logs.
- **The header middleware first:** before `UseStatusCodePages` and auth, so every response gets it.
- **Outgoing calls:** `HttpClient` sends `traceparent` on its own when an Activity is running, so the
  trace can continue at the next service.

### Checked
- Build 0 errors, `dotnet format` clean, 10 tests pass.
- Your app: `X-Trace-Id` on every response; a sent `traceparent` with `0af7…319c` came back as
  `X-Trace-Id: 0af7651916cd43dd8448eb211c80319c`; a 401's header matches the middle of its `traceId`.
- Scratch copy: the SQL line and the request line both show `TraceId:0af7…`, `ParentId:b7ad6b7169203331`;
  the person search logs `Path: /api/persons`, and "hansen" appears nowhere in the log.
- Production mode: one JSON object per line, with `State.StatusCode` and `Scopes[0].TraceId`.

### Mistakes
None. Added the missing comment above `AddHttpLogging` and fixed the JSON indentation (8 → 6 spaces).

## Step 9b: the worker continues the request's trace

**Spotlight: a trace across a queue.** The POST's Activity **ends with the 202**; the worker runs later on
another thread, where `Activity.Current` is empty. So the request **saves its `traceparent`** on the
import run, and the worker starts a **child Activity** from it: same trace id, a new span id, `ParentId` =
the POST's span. Every worker line (the importers, the SQL, the Brreg `HttpClient` calls) then carries the
POST's trace id. Step 11 does the same with a RabbitMQ message header instead of a column. Interview line:
"The trace id survives the queue: the request stores its traceparent with the job, and the worker starts a
child activity from it, so one trace id finds the request and the whole background run."

```csharp
// ImportEndpoints.Start
var run = new ImportRun
{
    Status = ImportStatus.Queued,
    QueuedAt = DateTimeOffset.UtcNow,
    TraceParent = Activity.Current?.Id, // the whole "00-<trace>-<span>-01" string
};

// ImportWorker, right after `if (run is null) continue;`
using var activity = new Activity("ImportRun");
if (run.TraceParent is not null)
    activity.SetParentId(run.TraceParent);
activity.Start();
```
`ImportRun.TraceParent` (`HasMaxLength(55)`), migration `ImportRunTraceParent`, and `ImportRunDto.TraceId`
= `r.TraceParent?.Split('-')[1]`, the part to search the logs for.

### Why it's built this way
- **Trace id = the correlation id.** The trace id is the same for the whole flow; the span id says which
  piece (the request, the worker run). You search the logs by the trace id only. The old pattern, a
  hand-made `X-Correlation-Id` GUID with its own middleware and log scope, is what .NET now does built in.
  The only hand-made part is the bridge across the queue: no framework can see into it.
- **An Activity** is one unit of work in a trace (a "span"): trace id, span id, parent id, start and end.
  Not a thread: it lives in an `AsyncLocal`, so it follows the `await` chain and every log line in that
  work picks it up.
- **`new Activity` vs `ActivitySource`:** with OpenTelemetry you'd create activities from an
  `ActivitySource`, which only makes one when a listener is installed. `new Activity(...).Start()` always
  works, so the logs get the id without any package.
- **`using var`** stops the Activity at the end of the loop pass, so the next run starts clean.
- **Store the whole `traceparent`**, not just the trace id: the parent span id is what makes the worker a
  child of the POST.

### Checked
- Build 0 errors, `dotnet format` clean, 10 tests pass; the migration adds `trace_parent varchar(55)`.
- Your app: a POST with `traceparent: 00-4bf92f…4736-00f067aa0ba902b7-01` → 202 with
  `"traceId": "4bf92f3577b34da6a3ce929d0e0e4736"`; run 7 stored
  `00-4bf92f…4736-a4cf9dd7bbf16631-01` (the POST's own span) and finished Succeeded, 7194 read,
  26413 roles. `GET /api/imports/7` shows the trace id; run 6 (older) shows `null`.
- Scratch copy (same code, a real import): every worker line, "Import run 1 started", the pages, the
  roles, the Brreg `HTTP GET` lines, "finished: Succeeded", showed `TraceId:4bf92f…`, with `ParentId` =
  the stored span id; no worker line without it.

### Mistakes
None in the code. The first POST gave a 500 `BadImageFormatException`: `dotnet watch` hot-reloaded a new
entity property and a changed object initializer into the running app, and the patch was broken. A
restart (Ctrl+R) fixed it. Lesson: after an entity or migration change, restart; EF builds its model once
at startup anyway.

## Step 10a: the API in memory on a throwaway Postgres

**Spotlight: integration tests with `WebApplicationFactory` and Testcontainers.**
`WebApplicationFactory<Program>` boots the **real `Program.cs`** in the test process: the same DI,
middleware, auth and endpoints, with an `HttpClient` that calls it in memory (no port). **Testcontainers**
starts a real Postgres 17 in Docker for the run and removes it afterwards, so `ILike`, the constraints and
the migrations are tested on the real database. EF's in-memory provider isn't Postgres and would hide
those bugs. Like Laravel feature tests (`$this->get(...)`), but on a fresh real database. Interview line:
"My integration tests boot the real app with WebApplicationFactory and run it on a real Postgres from
Testcontainers, so the tests cover the same SQL and migrations as production."

```csharp
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Practice3", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", "a-test-only-signing-key-of-32-chars-plus");
    }

    public async Task InitializeAsync()   // start the container, migrate, before the app starts
    {
        await _postgres.StartAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString()).UseSnakeCaseNamingConvention().Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync() { await base.DisposeAsync(); await _postgres.DisposeAsync(); }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory> { public const string Name = "api"; }
```
`CompanyApiTests` (`[Collection(ApiCollection.Name)]`): an unknown company is 404 with `X-Trace-Id`; a
company saved through a scope's `AppDbContext` comes back from `GET /api/companies/{orgnr}`; a search
without a token is 401. Packages: Mvc.Testing 10.0.15, Testcontainers.PostgreSql 4.16.0.

### Why it's built this way
- **Migrate before the host starts:** the worker's first job (`MarkUnfinishedRunsAbandonedAsync`) queries
  `import_runs`. Production works the same way: migrations run before the app.
- **`UseEnvironment("Testing")`:** "Development" would load your local connection string and your
  user-secrets key; a test must never touch your `practice3` database.
- **`UseSetting` works with minimal hosting:** the connection string and the Jwt options are read lazily
  (in the `AddDbContext` lambda and the options binding), after the factory's settings are in.
- **A collection fixture:** one factory, so one container, shared by every API test class (10c adds more).
  So each test uses its own orgnr: the database is shared within a run.
- **`new DisposeAsync`:** `WebApplicationFactory` has `ValueTask DisposeAsync()`; xUnit 2's `IAsyncLifetime`
  wants `Task`. `new` hides the base one and calls it.
- **No `public partial class Program {}`:** .NET 10 makes the top-level `Program` visible to tests.

### Checked
- `dotnet format` clean; 13 tests pass (10 old, 3 new), about 4 s warm, 15 s on the first run.
- The postgres and ryuk containers are gone after the run; your `practice3` DB has no test row.

### Mistakes
None in the code. `dotnet test` in `Practice3.Api` only builds: that project has no tests. Run it from
`practice3/` (the solution) or `Practice3.Tests/`.

## Step 10b: a fake Brreg

**Spotlight: fake the HTTP edge, not the class.** An `HttpClient` is a pipeline of
**`HttpMessageHandler`s**: `BrregClient` → the resilience handler → the *primary* handler that opens the
socket. The test swaps **only the primary handler** for `FakeBrregHandler`, which returns fixed JSON. The
URLs `BrregClient` builds, the JSON mapping, the retries, the importers and the SQL all stay real. PHP:
Guzzle's `MockHandler` in a `HandlerStack`. An `IBrregClient` mock would skip the URL and JSON code, the
parts most likely to break. `ConfigureTestServices` runs **after** `Program.cs`, so it can change what the
app registered. Interview line: "I fake the outside API at the HTTP handler level, so my own client code,
the JSON mapping and the retry policy are still tested; only the network is replaced."

```csharp
// ApiFactory.ConfigureWebHost
builder.ConfigureTestServices(services =>
    services.AddHttpClient<BrregClient>().ConfigurePrimaryHttpMessageHandler(() => Brreg));

// FakeBrregHandler : HttpMessageHandler
protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
{
    var path = request.RequestUri!.AbsolutePath;
    Requests.Enqueue(path);
    var json = path switch
    {
        "/enhetsregisteret/api/enheter" => CompaniesPage,
        "/enhetsregisteret/api/enheter/910000004/roller" => FjordRoles,
        "/enhetsregisteret/api/enheter/910000012/roller" => KystRoles,
        _ => null,
    };
    return Task.FromResult(json is null
        ? new HttpResponseMessage(HttpStatusCode.NotFound)
        : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
}
```
The JSON is in `"""…"""` raw string literals (C# 11, like PHP's nowdoc): two valid made-up companies and a
broken orgnr; Kari Nordmann in both companies, a unit as auditor, a role with no holder.
`ImportTests`: the company import reads 3 and rejects 1, and both companies are saved; the role import
finds Kari once (`SingleAsync`) with DAGL and LEDE, and the auditor is a unit.

### Why it's built this way
- **Seeding the DB vs faking Brreg (practice2 vs here):** practice2's tests put rows **into the database**
  (`db.Companies.Add(...)`), because they tested the **read** side: given these rows, does the endpoint
  return the right JSON? Here the code under test is the **import**: it turns Brreg's JSON into rows. So
  the input is Brreg's JSON, and the rows are what we check. Seeding the DB would skip the very code being
  tested. Rule: fake what comes **into** the code under test. Both are used: `CompanyApiTests` seeds
  the DB (a read test), `ImportTests` fakes Brreg (a write test).
- **The tests call the importers directly**, from a scope, like the worker; 10c goes through the POST and
  the worker.
- **Assert the database, not only the counts:** the database is shared within a run, so the second test's
  company import finds the companies already there (updated/unchanged, not inserted).
- **`ConcurrentQueue`:** the role import makes five calls at the same time.
- **An unknown path is a 404**, like Brreg for an unknown orgnr, so a test can never reach the network.

### Checked
- `dotnet format` clean; 15 tests pass (13 old, 2 new), 4 s.

### Mistakes
None in the code. Added a blank line after the `_postgres` field; renamed `ImportTest.cs` to
`ImportTests.cs` to match the class.

## Step 10c: auth tests and an import from POST to Succeeded

**Spotlight: test through the real doors.** The tests don't fake a user or turn auth off: each saves a user
with the scopes it needs and gets a token from the real `POST /api/auth/login`, so the hashing, the token,
the JwtBearer check and the policies all run. **No token → 401** (authentication), **a token without the
scope → 403** (authorisation). The import runs in the worker after the 202, so the test **polls the
`Location`** like a real client until `Succeeded` or `Failed`, with a limit: not a fixed `Task.Delay(5000)`,
which is slow when the import is fast and flaky when it's slow. Interview line: "The tests log in for real
and check 401 versus 403 per scope, and the import test posts, polls the Location until the background run
finishes, and checks the counts, so the queue, the worker and the fake Brreg are covered end to end."

```csharp
// ApiFactory: a client logged in as a new user with these scopes
public async Task<HttpClient> CreateClientWithScopesAsync(string scopes)
{
    var username = $"test-{Guid.NewGuid():N}";
    // save the user with IPasswordHasher<User> in a scope, then:
    var client = CreateClient();
    var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
    login.EnsureSuccessStatusCode();
    var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
    return client;
}

// AuthTests
[Theory]
[InlineData(null, HttpStatusCode.Unauthorized)]
[InlineData("", HttpStatusCode.Forbidden)]
[InlineData(Scopes.Read, HttpStatusCode.OK)]
public async Task Person_search_needs_the_read_scope(string? scopes, HttpStatusCode expected) { ... }

// ImportTests: POST, then poll response.Headers.Location every 200 ms, at most 10 s
Assert.Equal("Succeeded", run!.Status);
Assert.Equal(3, run.RolesSaved); // DAGL + REVI at FJORD, LEDE at KYST; BOBE skipped
```
Also: a reader's `POST /api/imports` is 403; an unknown user's login is 401.

### Why it's built this way
- **`[Collection(ApiCollection.Name)]`:** every class in the collection gets the **same** `ApiFactory`
  instance (one app, one container), made before the first test and disposed after the last. Tests in one
  collection also run **one at a time**, not in parallel: they share a database, and two imports at once
  would get a 409.
- **A new user per call (`Guid`):** the username index is unique and the database is shared.
- **`PasswordHash = ""` first:** `required` needs a value, and `HashPassword` takes the user.
- **`[InlineData(Scopes.Read, …)]`:** attribute arguments must be compile-time constants; `Scopes.Read` is a `const`.
- **Why the import's 403 is a `[Fact]`, not a row in a Theory:** the person search is read-only, so every
  row (401, 403, 200) is safe. The import's "allowed" row would start a real import in the worker: a
  side effect that can 409 or race the end-to-end test. The refusing rows (no token, no scope, read only)
  could be a Theory; the allowed case is the end-to-end test in `ImportTests`.
- **`Status is "Succeeded" or "Failed"`:** a C# 9 pattern, like `in_array` in one expression.

### Checked
- Build 0 errors, `dotnet format` clean, 21 tests pass (15 old, 6 new), three runs in a row.

### Mistakes
`ApiFactory.cs` had `using Microsoft.AspNetCore.Identity.Data;` (likely an IDE auto-import): that namespace
has its own `LoginRequest` (email + password), so `new LoginRequest(username, password)` became ambiguous.
And `using System.Net.Http.Headers;` was missing for `AuthenticationHeaderValue`. Fixed both.

## Step 11a: `ImportRunProcessor`

**Spotlight: separate how a job arrives from what the job does.** `ImportWorker` did two things: receive ids
from the in-memory channel, and run the import. RabbitMQ is a second way for ids to arrive; a second copy
of "run the import" would drift (the main project's `RabbitMqImportConsumer` has its own logic). So the
work moves into a scoped **`ImportRunProcessor`**, and each queue's consumer is a thin loop: take an id,
make a scope, call `ProcessAsync`. PHP: a queue worker's `handle()` calling one `ImportService->run($id)`,
whether the job came from Redis or the database. Interview line: "The consumer only receives; one scoped
processor does the work, so switching the transport from in-memory to RabbitMQ doesn't touch the import
logic."

```csharp
// ImportWorker: the consumer (watcher)
await foreach (var runId in queue.ReadAllAsync(stoppingToken))
{
    await using var scope = scopeFactory.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ImportRunProcessor>().ProcessAsync(runId, stoppingToken);
}

// ImportRunProcessor: the doer, scoped (its own DbContext per run)
public class ImportRunProcessor(AppDbContext db, CompanyImporter importer, RoleImporter roleImporter,
    ILogger<ImportRunProcessor> logger)
{
    public async Task ProcessAsync(long runId, CancellationToken ct) { /* the old loop body: trace, Running, import, result */ }
}
```
`Program.cs`: `builder.Services.AddScoped<ImportRunProcessor>();`

### Why it's built this way
- **The worker is a consumer (a dispatcher), not a router:** it always calls the same processor, and
  decides only *when*. It also owns the scope per run, and the in-memory clean-up after a restart
  (`MarkUnfinishedRunsAbandonedAsync`), which stays in the worker: only the in-memory queue loses its ids.
- **Scoped processor, singleton worker:** the worker lives as long as the app and can't hold a DbContext;
  the scope gives each run a fresh one.
- **`activity.Start()`** starts the trace (9b), not the import; it moved with the body.
- **Plan change:** no `traceparent` in the RabbitMQ message headers. The run row already stores it and the
  processor continues the trace from it, for both queues. A header is the standard way when the consumer
  is another service without your database (RabbitMQ.Client 7 adds it itself with OpenTelemetry).

### Checked
- Build 0 errors, `dotnet format` clean, 21 tests pass; the end-to-end import test now goes worker → processor.

### Mistakes
My guide showed the processor shortened with a `// … the try/catch, Attach, the counts …` placeholder, and
it was pasted as-is: it compiled, but the run would stay `Running` and nothing would import. The 10c
end-to-end test would have caught it (it waits for `Succeeded`). Copied in the full body; removed the
leftover `using System.Diagnostics;` from the worker.

## Step 11b: the RabbitMQ publisher

**Spotlight: one connection, a channel per publish, and the dual write.** A RabbitMQ **connection** is a TCP
socket plus a handshake: slow to open, so the app keeps **one** (`RabbitMqConnection`, a singleton). A
**channel** is a cheap lane inside it, opened per publish (the main project opened a connection per
message). The queue is **durable** (survives a broker restart), the message **persistent** (written to
disk), and **publisher confirms** make `BasicPublishAsync` wait until RabbitMQ has it, so the 202 is only
sent once the job is safe. **The dual write:** the run is saved to the database, *then* published; no
transaction spans both. If the publish fails, the run would stay `Queued` forever and block every POST with
409, so it's marked `Failed` and the caller gets 503. The full fix is a **transactional outbox** (save the
message in the same DB transaction; a loop publishes it). Interview line: "One long-lived connection with a
channel per publish, a durable queue with persistent messages and publisher confirms; and because the
database and the broker can't share a transaction, a failed publish marks the run Failed. The full fix
would be an outbox."

```csharp
// RabbitMqConnection.GetAsync: one connection, opened on first use, an async lock around it
if (_connection is not null) return _connection;
await _lock.WaitAsync(ct);               // SemaphoreSlim(1, 1): `lock` can't contain an await
try { _connection ??= await new ConnectionFactory { HostName = ..., Port = ... }.CreateConnectionAsync("practice3-api", ct); ... }
finally { _lock.Release(); }

// RabbitMqImportQueue.EnqueueAsync
await using var channel = await connection.CreateChannelAsync(
    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), ct);
await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
await channel.BasicPublishAsync(exchange: "", routingKey: queueName, mandatory: false,
    basicProperties: new BasicProperties { Persistent = true }, body: Encoding.UTF8.GetBytes(runId.ToString()), cancellationToken: ct);

// Program.cs: the switch, decided before the app is built
if (builder.Configuration.GetValue<string>("Queue:Provider") == "RabbitMq") { RabbitMqConnection + RabbitMqImportQueue }
else { InMemoryImportQueue + ImportWorker }

// ImportEndpoints.Start: a failed publish → Failed + 503
try { await queue.EnqueueAsync(run.Id, ct); }
catch (Exception ex) when (ex is not OperationCanceledException) { run.Status = Failed; ...; return 503; }
```
`QueueOptions` (`Provider`, `HostName`, `Port`, `QueueName` = `practice3-imports`); `appsettings.json` has
`"Queue": { "Provider": "InMemory", ... }`; run with `Queue__Provider=RabbitMq dotnet watch`.

### The whole import, from POST to done
```
CLIENT  POST /api/imports  (Bearer token)
  │
  ▼
① MIDDLEWARE  X-Trace-Id → HTTP log → authentication (401) → authorisation (403)
  │
  ▼
② ENDPOINT  ImportEndpoints.Start
     a run Queued/Running already? ───────────────────────────→ 409
     INSERT import_runs (Queued, trace_parent)
     queue.EnqueueAsync(id) ── fails (RabbitMQ down) → run Failed → 503
  │ ok
  ▼
     202 Accepted + Location: /api/imports/{id}     ← the request ends here
════════════════════════ background from here on ════════════════════════
③ QUEUE  holds the id          (which one: Program.cs, Queue:Provider)
     InMemory: Channel<long> in RAM          → lost on a restart
     RabbitMq: message in practice3-imports  → on disk, survives restarts
  │
  ▼
④ CONSUMER  takes the id, makes a DI scope
     InMemory: ImportWorker
     RabbitMq: RabbitMqImportConsumer        (step 11c)
  │
  ▼
⑤ PROCESSOR  ImportRunProcessor.ProcessAsync(id)
     continue the POST's trace → Running
     → CompanyImporter: Brreg pages → validate → upsert companies
     → RoleImporter: roles, 5 calls at a time → find-or-create persons
     → Succeeded / Failed + counts
  │
  ▼
⑥ ACK  (RabbitMq only, 11c): "done" → RabbitMQ deletes the message

CLIENT polls GET /api/imports/{id}:  Queued → Running → Succeeded
```

### Why it's built this way
- **No connection in the constructor:** constructors can't `await`, and if RabbitMQ were down at startup
  the app wouldn't start; this way only the POST fails (503).
- **The second `null` check inside the lock:** two requests can pass the first check together; only the
  first one through the lock opens the connection.
- **Automatic recovery:** RabbitMQ.Client 7 reconnects the same connection by itself after a broker restart.
- **`exchange: ""`:** the default exchange delivers to the queue named by the routing key; no setup.
- **The provider is read from configuration directly:** registrations are decided before the app is
  built, when `IOptions` doesn't exist yet. The endpoint only knows `IImportQueue`.
- **`run.Error` keeps the details** for us; the caller gets only the general 503 title.

### Checked
- Scratch copy with a throwaway RabbitMQ: 202 and a durable queue with 1 persistent message (payload `1`,
  delivery_mode 2); one connection `practice3-api` with 0 open channels; RabbitMQ stopped → 503 in 5 ms
  and the run `Failed` with the reason, the next POST 503 again (not 409); RabbitMQ started → the
  connection recovered by itself, the next POST 202 after ~6 s.
- Your app: RabbitMQ down → 503 (run 8 `Failed`, "Could not queue the run: None of the specified
  endpoints were reachable"); `docker start company-registry-rabbitmq-1` → 202 (run 9 `Queued`); the
  next POST 409; the management UI shows `practice3-imports` durable with 1 ready message, 0 consumers,
  and one connection `practice3-api`. Build 0 errors, `dotnet format` clean, 21 tests pass.

### Mistakes
None. Run 9 is left waiting in the queue on purpose: the 11c consumer picks it up.

## Step 11c: the RabbitMQ consumer

**Spotlight: ack after the work, so a run is never lost (at-least-once delivery).** RabbitMQ **pushes** each
message into the consumer's handler (`ReceivedAsync`), and the handler **acks** only after `ProcessAsync`
has finished; the ack is what deletes the message. If the app stops mid-run there is no ack: the connection
closes, RabbitMQ puts the message back (Ready), and on the next start delivers it again with
`Redelivered = true`. So a run is never lost, but it can run **more than once**: that's **at-least-once
delivery**, and why the work must be safe to repeat (the import upserts: run 10 found all 7180 companies
unchanged, so a second run changes nothing). **Prefetch 1:** RabbitMQ sends the next message
only after the ack, so one import runs at a time. PHP: php-amqplib's `basic_consume()` with `no_ack: false`
and `$msg->ack()` as the callback's last line. Interview line: "Manual ack after the work and prefetch 1: a
run cut short by a restart is delivered again, so delivery is at-least-once and the processing has to be
idempotent."

```csharp
// ExecuteAsync: RabbitMQ may be down at startup; retry instead of stopping the app
while (!stoppingToken.IsCancellationRequested)
{
    try { await ConsumeAsync(stoppingToken); }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        logger.LogWarning("RabbitMQ is not reachable ({Reason}); retrying in 5 s", ex.Message);
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
    }
}

// ConsumeAsync: a channel, the publisher's durable queue, prefetch 1, then the handler RabbitMQ calls
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, message) =>
{
    try
    {
        var runId = long.Parse(Encoding.UTF8.GetString(message.Body.Span));
        if (message.Redelivered)
            logger.LogWarning("Import run {RunId} delivered again: it didn't finish last time", runId);
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ImportRunProcessor>().ProcessAsync(runId, stoppingToken);
        }
        await channel.BasicAckAsync(message.DeliveryTag, multiple: false);   // done: RabbitMQ deletes it
    }
    catch (OperationCanceledException) { }   // the app is stopping mid-run: no ack, so it's delivered again
    catch (Exception ex)                      // a poison message: logged and dropped
    {
        logger.LogError(ex, "Could not process an import message; dropping it");
        await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false);
    }
};
await channel.BasicConsumeAsync(queueName, autoAck: false, consumer, stoppingToken);
await Task.Delay(Timeout.Infinite, stoppingToken);   // keeps the channel open until the app stops
```
`Program.cs`, in the `RabbitMq` branch: `builder.Services.AddHostedService<RabbitMqImportConsumer>();`

### Why it's built this way
- **`autoAck: false`:** with auto-ack, RabbitMQ deletes the message the moment it's sent, and a crash
  mid-import loses the run.
- **Prefetch 1:** without it, RabbitMQ pushes every waiting message into the app at once. The POST's 409
  already allows one run at a time; prefetch 1 is the same rule on the consumer side.
- **`OperationCanceledException`: neither ack nor nack.** Closing the channel returns an unacked message to
  the queue by itself. Until it runs again, the run stays `Running` in the database, so a new POST gets 409
  and no second run starts beside it.
- **No `Abandoned` marking** in RabbitMQ mode: the in-memory worker needs it because its channel forgets the
  ids on a restart; a RabbitMQ message survives, so the run is continued instead.
- **Any other exception: nack with `requeue: false`.** Requeued, a message that always fails (a *poison
  message*, e.g. a broken body) would loop forever. **Known gap (accepted for a demo):** if the database fails
  during a run, its message is dropped and the run stays `Queued`/`Running`, so every new POST gets 409.
  Fixed by hand: `update import_runs set status = 'Failed' where status in ('Queued', 'Running');`.
  Production would add retries with backoff, then a **dead-letter queue** (a second queue that keeps a
  failed message for someone to look at), and mark the run `Failed`. That was step 12, skipped: more than
  a mid-level demo needs. Interview line: "A message can arrive twice, and my import is an upsert, so
  that's harmless. In production I'd add retries and a dead-letter queue, so a failing message is kept
  instead of dropped."
- **The retry loop in `ExecuteAsync`:** since .NET 6, an exception that escapes a `BackgroundService` stops
  the whole app. The loop covers RabbitMQ being down at startup; a broker restart later is handled by the
  client's automatic recovery (11b), which also re-registers the consumer.
- **`Redelivered` is only a hint** ("this may have run before"), not proof; idempotent processing is what
  makes a second run harmless.
- **One connection:** the consumer reuses the publisher's `RabbitMqConnection`, with its own channel.

### Checked
- Scratch copy with a throwaway RabbitMQ: RabbitMQ down at startup → the API still answers, the log shows
  `RabbitMQ is not reachable (None of the specified endpoints were reachable); retrying in 5 s`, and about
  6 s after RabbitMQ starts, `Waiting for import runs on RabbitMQ queue practice3-imports`. App stopped
  mid-import → started again → `Import run 2 delivered again: it didn't finish last time` → `Succeeded`;
  Ready 0, Unacked 0, Consumers 1.
- Your app: run 9, waiting since 11b, was picked up as soon as the consumer started → `Succeeded` (7180
  read, 26375 roles), with the trace id of its POST 1.5 h earlier. The restart test, run 10: 202, a second
  POST 409; Ctrl+C mid-import → Ready 1; started again → Unacked 1, Ready 0 → `Succeeded` (7180 unchanged,
  26378 roles) → all 0. Its `startedAt` (16:24:55 UTC) is the second attempt's: the processor sets it on
  every attempt. The finished log line still has the POST's trace id (`912404…`). RabbitMQ's counters:
  2 published, 2 acked, 0 left. Build 0 errors, `dotnet format` clean, 21 tests pass (still on the
  in-memory queue; the RabbitMQ path was checked by hand, above).

### Mistakes
None.

---

## Step 15: a global error handler

**Spotlight: one place for unexpected errors.** Expected errors (400, 404, 409) are returned by the
endpoints themselves. An exception nobody catches used to give an empty 500 in production (and the stack
trace page in Development). `app.UseExceptionHandler()` catches it in one place, logs it, and returns the
same standard JSON as every other error (ProblemDetails) with status 500 and the trace id. The details stay
in the log, so a caller never sees the internals. PHP: `set_exception_handler()`, built into the pipeline.
Interview line: "Expected errors are returned by the endpoints; unexpected ones go to one global exception
handler, which logs them and returns a ProblemDetails 500 with a trace id, so a user can quote the id and I
can find the log lines."

```csharp
app.Use(async (context, next) =>
{
    var traceId = Activity.Current?.TraceId.ToString();
    context.Response.OnStarting(() =>              // just before the headers go out
    {
        context.Response.Headers["X-Trace-Id"] = traceId;
        return Task.CompletedTask;
    });
    await next();
});
app.UseHttpLogging();
app.UseExceptionHandler(); // an unexpected exception → a ProblemDetails 500, with no internals
```

The test (`ErrorTests.cs`) swaps one service for a version that always throws:
```csharp
var app = factory.WithWebHostBuilder(builder =>
    builder.ConfigureTestServices(services => services.AddSingleton<IPasswordHasher<User>, ThrowingHasher>()));
```

### Why
- **No arguments needed:** `UseExceptionHandler()` uses the ProblemDetails service from `AddProblemDetails()`
  (step 1). Without it, the app would refuse to start.
- **After `UseHttpLogging`:** middleware is an onion; the logging layer sits outside the handler, so it sees
  the finished 500, and the request's log line says `StatusCode: 500`.
- **`OnStarting` for the trace header:** the handler starts the response over, which clears every header set
  before. A header added in `OnStarting` is added just before the response is sent, so it survives.
- **Swapping a service in a test:** `WithWebHostBuilder` + `ConfigureTestServices` runs the same API with one
  registration replaced: a common way to test an error path you can't cause from outside.
- **Later (17):** an `IExceptionHandler` class turns one specific exception into a specific status (409).

### Checked
- Scratch copy: the new test fails without the line (the exception reaches the caller) and passes with it.
  A forced exception gave `500`, `application/problem+json`, a `traceId` in the body equal to `X-Trace-Id`,
  no exception message; the log had `ExceptionHandlerMiddleware` with the exception and one request line with
  `StatusCode: 500`.
- Your code: build 0 errors, `dotnet format` clean, 22 tests pass. After the clean-up, `boom` is an ordinary
  401 again, with the trace header.

### Mistakes
- `app.UseHttpLogging();` ended up twice (once more below the new line), so every request would have been
  logged twice. Removed.
- The temporary `boom` line was still in `Login` (check list step 3). Removed.

## Step 16: caching a company in memory

**Spotlight: cache-aside with `IMemoryCache`.** A company changes at most once a day (at the import), but
every page view reads it from the database again. **Cache-aside:** look in the cache first; on a miss,
read the database and put the result in the cache with an expiry. `IMemoryCache` is a key-value store
inside the app's own process: no disk, no network, no serialisation; the object is simply kept. PHP had
to use a disk, APCu or Redis, because each PHP request starts from nothing. An ASP.NET Core app is one
long-running process serving every request, so its own memory survives between requests. Interview line:
"I cache a company by key for 2 hours with cache-aside in `IMemoryCache`. A miss reads the database and
fills the cache; 'not found' isn't cached. In-memory is per instance and lost on a restart. With several
instances I'd use Redis behind `IDistributedCache`, or `HybridCache`, which does both."

`Program.cs`, below `AddValidation()`:
```csharp
builder.Services.AddMemoryCache(); // IMemoryCache: a key-value store in this app's memory
```

`CompanyEndpoints.cs`, `GetByOrgnr` gets `IMemoryCache cache` from DI and, after the orgnr validation:
```csharp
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
```

The test (`CompanyApiTests.cs`) proves the second read comes from memory: it renames the row straight in
the database between two reads, and both reads still return the old name.
```csharp
await db.Companies.Where(c => c.Orgnr == "987654309")
    .ExecuteUpdateAsync(s => s.SetProperty(c => c.Name, "RENAMED AS"));
```

### Why
- **Memory, not disk:** a lookup by primary key in Postgres takes about 1 ms. A disk cache would read a
  file and deserialise JSON, which is hardly faster. Memory is the only cache that's clearly faster here.
- **2 hours, not 5 minutes:** the expiry follows how often the data changes. Companies change once a day
  at the import, so 2 hours is safe. The cost of a longer expiry is **stale data** (up to 2 hours of the
  old name after an import), not memory: a `CompanyDto` is a few hundred bytes, so all 7,166 companies are
  a few MB. To cache longer, clear the entry when the data changes: `cache.Remove($"company:{orgnr}")`
  in the importer. Then the expiry is only a safety net. If memory ever matters, `SizeLimit` caps the cache.
- **"Not found" isn't cached:** a company missing now may come with the next import. A cached 404 would
  hide it for 2 hours.
- **A `CompanyDto`, not the entity:** the cache keeps what the endpoint returns. A tracked entity would hold
  on to its `DbContext`, which is disposed after the request.
- **On Render free:** the app sleeps after 15 idle minutes, and the cache goes with it. The first read after
  waking goes to the database. That's expected with an in-memory cache.
- **Not shared between instances:** two instances have two caches, and they can disagree for up to 2 hours.
  This is the case for Redis (`IDistributedCache`) or `HybridCache`, one interview sentence; one instance
  doesn't need it.

### Checked
- Scratch copy: the new test fails without the cache (the second read sees `RENAMED AS`) and passes with it.
- Your code matched the guide. Then the expiry was changed to `TimeSpan.FromHours(2)`, at your request.
  Build 0 errors, `dotnet format` clean, 26 tests pass.
- Real app on a spare port (5099), local database. `810733772` twice: SQL on the first read only; the
  second was 200 with no SQL. `974760673` twice: 404 both times, with SQL each time.

### Mistakes
- None.

## Step 17a: an admin note, and the lost update

**Spotlight: optimistic concurrency (17a shows the problem).** A **lost update**: two admins open the same
note; A saves, then B saves on top of what B read, and A's text is gone with no error. **Pessimistic
locking** (`SELECT … FOR UPDATE`) locks the row while someone edits it, and everyone else waits: not for
web apps, where a page can stay open for an hour. **Optimistic:** no lock; each row has a version, the
client sends back the version it read, and the UPDATE says `WHERE … AND version = <what you read>`. 0 rows
changed = someone saved in between → **409 Conflict**; the client reads again and retries (17b). PHP: a
hand-made `version` column and `UPDATE … SET version = version + 1 WHERE id = ? AND version = ?`, then
`rowCount()`. Interview line: "Optimistic concurrency: each row has a version, rowversion in SQL Server or
xmin in Postgres. EF adds it to the UPDATE's WHERE; if no row matches it throws
`DbUpdateConcurrencyException`, which I turn into a 409, and the client re-reads and retries."

`Data/Company.cs` gets `public string? Note { get; set; }`, with `HasMaxLength(2000)` in
`CompanyConfiguration`, and a migration:
```bash
cd practice3/Practice3.Api
dotnet ef migrations add CompanyNote && dotnet ef database update   # one AddColumn: note, varchar(2000), nullable
```

`Contracts/CompanyNoteDto.cs`:
```csharp
public record CompanyNoteDto(string? Note);

public record UpdateNoteRequest([property: MaxLength(2000)] string? Note);
```

`Endpoints/CompanyEndpoints.cs`, two routes in `Map`:
```csharp
group.MapGet("/{orgnr}/note", GetNote);
group.MapPut("/{orgnr}/note", UpdateNote)
    .RequireAuthorization(Scopes.Import) // admin only: in this app, the import scope is the admin's
    .ProducesValidationProblem();
```
and the save:
```csharp
// Tracked (no AsNoTracking): EF sees the change and writes an UPDATE of the note column only.
var company = await db.Companies.FirstOrDefaultAsync(c => c.Orgnr == orgnr, ct);
if (company is null)
    return TypedResults.NotFound();

company.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
await db.SaveChangesAsync(ct);
```

The test (`CompanyNoteTests.cs`) logs in an admin and a reader: the reader's PUT is 403, the admin's is 200,
and the reader reads the admin's note.

### Why
- **The first thing a person edits:** everything else in this API comes from Brreg. The import never sets
  the note, so it survives every import.
- **Its own endpoint, not in the cached company:** step 16 caches the company for 2 hours, so a note in it
  could show the old text after a save. Here, a save is seen at once.
- **PUT:** replaces the note with what you send; sending it twice gives the same result (idempotent).
  Whitespace only = no note (`null`).
- **Two policies:** the group requires the read scope, and the PUT adds the import scope: both must pass.
  The import scope is the admin's here; a bigger app would give editing its own scope (`companies.write`).
- **`[property: MaxLength(2000)]`:** `AddValidation()` (step 3) checks the body too: 2001 characters give a
  ProblemDetails 400 before the handler runs. The database column has the same limit.
- **EF writes only what changed:** `UPDATE companies SET note = @p0 WHERE orgnr = @p1`. No version in the
  WHERE yet: that's the lost update. 17b adds `AND xmin = @p2`.

### Checked
- Scratch copy (with a copy of the local database): save and read back, 403 for the reader, 400 for 2001
  characters, 404 for an unknown company; a second PUT silently replaced the first. 27 tests pass. The 17b
  design was built and tested there too (28 tests), before this guide.
- Your code: the migration has one `AddColumn` (`note`, `character varying(2000)`, nullable) and is applied;
  your database shows `Invoice sent` on 810733772, so the lost update ran. Build 0 errors, `dotnet format`
  clean, no pending model changes, 27 tests pass.

### Mistakes
- `CompanyNoteDto.cs` had no `namespace Practice3.Api.Contracts;`. It still compiled, because a type in the
  global namespace is visible everywhere, but the records sat outside the project's namespaces. Added.
- Blank lines: one missing above the note's comment in `Company.cs`, one too many above `GetNote`. Fixed.

## Step 17b: the version, and a 409 instead of a lost update

**Spotlight: a row version in the WHERE.** Every Postgres row has a hidden system column `xmin`: the id of
the transaction that last wrote it, so every UPDATE changes it. Npgsql maps a `uint` marked
`IsRowVersion()` to it, with no new column (SQL Server: `rowversion`). EF then writes
`UPDATE companies SET note = @p0 WHERE orgnr = @p1 AND xmin = @p2 RETURNING xmin`: 0 rows changed →
`DbUpdateConcurrencyException`. The client gets the version with the note and sends it back with the save.
One `IExceptionHandler` turns the exception into a ProblemDetails 409 for every endpoint. Interview line:
"I map xmin as a row version. The client gets the version with the data and sends it back with the save; I
set it as the original value, so EF puts it in the WHERE. If no row matches, EF throws
`DbUpdateConcurrencyException`, and an `IExceptionHandler` turns it into a 409. The HTTP-standard variant is
an ETag with If-Match and a 412."

`Data/Company.cs` gets `public uint Version { get; set; }`, and `CompanyConfiguration`:
```csharp
company.Property(c => c.Version).IsRowVersion(); // xmin: a system column, so no column is added
```
The migration says `AddColumn … "xmin" … rowVersion: true`, but its SQL has no `ALTER TABLE`, only the
`__EFMigrationsHistory` insert (`dotnet ef migrations script CompanyNote CompanyVersion` shows it).

The save in `UpdateNote`, the one line that matters:
```csharp
// Compare with the version the client read, not the one just loaded.
db.Entry(company).Property(c => c.Version).OriginalValue = request.Version;

company.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
await db.SaveChangesAsync(ct);

// EF reads the new xmin back after the UPDATE: the client can save again with it.
return TypedResults.Ok(new CompanyNoteDto(company.Note, company.Version));
```

`Errors/ConcurrencyExceptionHandler.cs`, registered with
`builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();`:
```csharp
public class ConcurrencyExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not DbUpdateConcurrencyException)
            return false;   // not mine: the next handler, and in the end the 500 from step 15

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Someone else saved this first",
                Detail = "Read it again to get the current version, then save again.",
            },
        });
    }
}
```

The test `A_save_based_on_an_old_read_is_409_and_changes_nothing`: one read, two saves with the same
version. The first is 200 with a new version, the second 409 `application/problem+json`, and the note is
still the first one.

### Why
- **`OriginalValue = request.Version` is the key line.** Without it, EF compares with the version it just
  loaded, which is always current: nothing would ever conflict. Tested: without the line the second save
  is 200 and overwrites.
- **What the version protects (your question):** the token is on the `Company` entity, so **every** EF
  UPDATE of a company row checks it, not only the note's. But a check is only as old as the version it
  compares with. Only the note endpoint takes the version from the client, because the note is the only
  thing a person edits; the importer compares with the version it loaded itself, milliseconds earlier. So:
  - A note saved in that short window while the importer saves the same company makes the importer's save
    throw, and the run ends `Failed`. Rare, and the safe direction: nothing is overwritten; run it again.
    (This needed a fix, see "Checked": after a failed save the `DbContext` still tracked the failed
    changes, so recording `Failed` failed too, and the run stayed `Running`.)
  - `xmin` is per row: an import that renames a company also moves its version. An admin who read the note
    before that import gets a 409 even though the note didn't change. The row did, so re-reading is right.
  - `ExecuteUpdate`/`ExecuteDelete` (and raw SQL) skip the check: they don't go through change tracking.
  - Roles, persons and import runs have no token. A new editable field would use the same pattern: the
    version goes out with the data and comes back with the save.
- **The version in the body, not a header:** simple to read and to test. The HTTP way is an `ETag` header
  on the GET and `If-Match` on the PUT, with 412 Precondition Failed: one interview sentence.
- **No version sent = 0:** that never matches a real `xmin`, so a save without reading first is a 409.
- **`IExceptionHandler`, not a try/catch in the endpoint:** one class maps the exception for every endpoint
  that saves. It's the step 15 pipeline: `UseExceptionHandler()` asks each registered handler in order;
  `false` passes the exception on, ending in the 500.
- **No error in the log for a 409:** in .NET 10 the exception middleware doesn't log an exception that a
  handler has handled. A conflict is expected, not a bug.
- **Not in the cached company GET:** a cached version would be up to 2 hours old, and every save based on
  it would be a 409 until the cache expired.

### Checked
- Scratch copy (with a copy of the local database): `GET` gave a version; a save with it was 200 with a new
  version; a second save with the same old version was a 409 ProblemDetails with a `traceId`; the note
  stayed the first one. The SQL had `AND xmin = @p2` and `RETURNING xmin`. No `fail:` line in the log. 28
  tests pass, including the import tests. Without the `OriginalValue` line, the new test fails (200, not 409).
- Your code matched the guide (only final newlines added). Migration applied; your database shows
  `Call on Monday` on 810733772, so A's save survived B's 409. Build 0 errors, `dotnet format` clean, no
  pending model changes, no vulnerable packages, 28 tests pass.
- **A bug found while checking the importer's side, fixed:** after a failed `SaveChanges`, the `DbContext`
  still tracks the changes that failed. `ImportRunProcessor` then saved the run's `Failed` status with the
  same context, so EF tried the failed changes again, threw again, and the run stayed `Running`, which
  makes every later `POST /api/imports` a 409. It was possible before (any database error in the import);
  17b added a new way to hit it. Fix: `db.ChangeTracker.Clear();` before attaching the run again. The test
  `A_failed_save_ends_the_run_as_Failed_not_stuck_in_Running` fakes a Brreg company with a 501-character
  name (the column holds 500): red before the fix (the second save threw), green after. 29 tests pass.
  Interview line: "After a failed SaveChanges, the DbContext still holds the failed changes; clear the
  change tracker, or use a new context, before saving anything else."
- README, the frontend's Docs page and the walk-through now list the note endpoints, caching and optimistic
  concurrency. `npm run lint` and `npm run build` pass.

### Mistakes
- None.
