using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Practice3.Api.Auth;
using Practice3.Api.Brreg;
using Practice3.Api.Data;
using Practice3.Api.Endpoints;
using Practice3.Api.Import;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // the standard JSON error format (RFC 9110)
builder.Services.AddValidation(); // [Range] etc. on minimal API parameters → automatic 400
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Practice3"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddHttpClient<BrregClient>(http =>
    {
        http.BaseAddress = new Uri("https://data.brreg.no/");  // the trailing / matters
        http.DefaultRequestHeaders.UserAgent.ParseAdd("practice3-api/1.0");
    })
    .AddStandardResilienceHandler();

builder.Services.AddScoped<CompanyImporter>();
builder.Services.AddScoped<RoleImporter>();

// One queue instance, reachable by two types: the endpoint writes through the interface,
// the worker reads from the class.
builder.Services.AddSingleton<InMemoryImportQueue>();
builder.Services.AddSingleton<IImportQueue>(sp => sp.GetRequiredService<InMemoryImportQueue>());
builder.Services.AddHostedService<ImportWorker>();

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.Section))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

var app = builder.Build();

app.UseStatusCodePages(); // an error response with no body gets a body

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

CompanyEndpoints.Map(app);
ImportEndpoints.Map(app);
PersonEndpoints.Map(app);
AuthEndpoints.Map(app);

app.Run();