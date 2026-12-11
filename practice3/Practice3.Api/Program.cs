using System.Diagnostics;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Practice3.Api.Auth;
using Practice3.Api.Brreg;
using Practice3.Api.Data;
using Practice3.Api.Endpoints;
using Practice3.Api.Errors;
using Practice3.Api.Import;
using Practice3.Api.Import.RabbitMq;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // the standard JSON error format (RFC 9110)
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>(); // DbUpdateConcurrencyException → 409
builder.Services.AddValidation(); // [Range] etc. on minimal API parameters → automatic 400
builder.Services.AddMemoryCache(); // IMemoryCache: a key-value store in this app's memory

// One log line per request: method, path, status, duration. No query string: it can hold a person's name.
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode | HttpLoggingFields.Duration;
    options.CombineLogs = true;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Practice3"))
        .UseSnakeCaseNamingConvention());

// GET /health: 200 when the app runs and the database answers. Render checks it after every deploy.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.AddHttpClient<BrregClient>(http =>
    {
        http.BaseAddress = new Uri("https://data.brreg.no/");  // the trailing / matters
        http.DefaultRequestHeaders.UserAgent.ParseAdd("practice3-api/1.0");
    })
    .AddStandardResilienceHandler();

builder.Services.AddScoped<CompanyImporter>();
builder.Services.AddScoped<RoleImporter>();
builder.Services.AddScoped<ImportRunProcessor>();

//===============================
// The queue for run ids: in memory by default, RabbitMQ with Queue__Provider=RabbitMq.
builder.Services.AddOptions<QueueOptions>().Bind(builder.Configuration.GetSection(QueueOptions.Section));
if (builder.Configuration.GetValue<string>("Queue:Provider") == "RabbitMq")
{
    builder.Services.AddSingleton<RabbitMqConnection>();
    builder.Services.AddSingleton<IImportQueue, RabbitMqImportQueue>();
    builder.Services.AddHostedService<RabbitMqImportConsumer>();
}
else
{
    // One queue instance, reachable by two types: the endpoint writes through the interface,
    // the worker reads from the class.
    builder.Services.AddSingleton<InMemoryImportQueue>();
    builder.Services.AddSingleton<IImportQueue>(sp => sp.GetRequiredService<InMemoryImportQueue>());
    builder.Services.AddHostedService<ImportWorker>();
}
//===============================

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.Section))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// AUTHENTICATION: read "Authorization: Bearer <token>" and check the signature, issuer, audience and expiry.
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false; // keep "sub", "name", "scope" as they are
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Value.Issuer,
            ValidAudience = jwt.Value.Audience,
            IssuerSigningKey = TokenService.CreateSigningKey(jwt.Value)
        };
    });

// AUTHORISATION: a policy per scope, and a fallback for every endpoint that names no policy.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Scopes.Read, policy => policy.RequireClaim("scope", Scopes.Read))
    .AddPolicy(Scopes.Import, policy => policy.RequireClaim("scope", Scopes.Import));

var app = builder.Build();

// ASP.NET starts an Activity per request with a W3C trace id: the caller's (from a traceparent
// header) or a new one. Return it, so a caller can quote it, and it's the id in our log lines.
app.Use(async (context, next) =>
{
    // Set just before the headers go out: the exception handler starts an error response over, which
    // clears every header set earlier, so setting it here directly would lose it on a 500.
    var traceId = Activity.Current?.TraceId.ToString();
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Trace-Id"] = traceId;
        return Task.CompletedTask;
    });
    await next();
});
app.UseHttpLogging();
app.UseExceptionHandler(); // an unexpected exception → a ProblemDetails 500, with no internals

app.UseStatusCodePages(); // an error response with no body gets a body

// The React frontend, when it has been built into wwwroot (the Docker image does that).
// Locally the Vite dev server serves it instead, so there is nothing to serve here.
var hasFrontend = app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists;
if (hasFrontend)
{
    app.UseDefaultFiles(); // "/" → index.html
    app.UseStaticFiles(); // before authentication: the app's files need no token
}

app.UseAuthentication(); // who are you? (sets the user from the token)
app.UseAuthorization(); // may you? (checks the endpoint's policy)

app.MapHealthChecks("/health").AllowAnonymous();

// The OpenAPI document and a page to read and try it (Scalar) at /docs.
if (app.Configuration.GetValue<bool>("Docs:Enabled"))
{
    app.MapOpenApi().AllowAnonymous(); // the fallback would give the document a 401 too
    app.MapScalarApiReference("/docs", o => o.WithTitle("Practice3 API").DisableAgent().DisableTelemetry())
        .AllowAnonymous();
}

CompanyEndpoints.Map(app);
ImportEndpoints.Map(app);
PersonEndpoints.Map(app);
AuthEndpoints.Map(app);

if (hasFrontend)
{
    // Paths like /companies/912855414 are React routes, so they get the app's index.html.
    // "nonfile" skips paths with a file extension (/assets/*.js); the regex leaves unknown /api paths alone.
    app.MapFallbackToFile("{*path:nonfile:regex(^(?!api/).*$)}", "index.html").AllowAnonymous();
}

// On Render: bring the database up to date, then create the users named in the configuration.
// Locally and in the tests this is off; there the migrations run by hand or in the test factory.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await UserSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(), app.Configuration);
}

app.Run();