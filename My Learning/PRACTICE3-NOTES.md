# Practice3 notes: the API, a third time

The third rebuild, in `practice3/`. New in this round: **minimal APIs** instead of controllers, a
**`persons` table** derived from the roles, the queue behind an **`IImportQueue` interface** from the start,
then **RabbitMQ** (retries, a dead-letter queue, the correlation id in the message) and **SQL Server** as a
second database provider. Each step has a short spotlight (the one concept, said the interview way), the
code and a check list. The concepts are in [DOTNET-CONCEPTS.md](DOTNET-CONCEPTS.md) ("concept N"); the
earlier rounds are in [PRACTICE2-NOTES.md](PRACTICE2-NOTES.md).

| Step | What | Status |
|---|---|---|
| 1 | Empty minimal API, a solution, a route group with hard-coded data, typed results, ProblemDetails 404s | ✅ |
| 2 | `Company` entity, `AppDbContext`, first migration (db `practice3`) | ⏳ |
| 3 | GET by orgnr and search with paging, from the database | ⏳ |
| 4 | MOD11 validation with xUnit tests | ⏳ |
| 5 | Typed Brreg client with resilience | ⏳ |
| 6 | Importer, `import_runs`, `IImportQueue` + in-memory queue, background worker | ⏳ |
| 7 | Roles and **persons**: one person row per name + birth date, search a person's companies | ⏳ |
| 8 | Users, login, JWT, scope policies, a fallback policy | ⏳ |
| 9 | Correlation id middleware and structured logs, carried into the worker | ⏳ |
| 10 | Integration tests: `WebApplicationFactory`, Testcontainers, a fake Brreg | ⏳ |
| 11 | **RabbitMQ**: publisher and consumer behind `IImportQueue`, the correlation id in the message headers | ⏳ |
| 12 | **RabbitMQ**: retries, a dead-letter queue, an idempotent consumer, a Testcontainers RabbitMQ test | ⏳ |
| 13 | **SQL Server** as a second EF provider: a config switch, migrations per provider, tests on both | ⏳ |
| 14 | (optional) Quality gates: husky + lint-staged, CI as a required check | ⏳ |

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
