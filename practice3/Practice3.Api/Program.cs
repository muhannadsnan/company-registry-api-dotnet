using Microsoft.EntityFrameworkCore;
using Practice3.Api.Brreg;
using Practice3.Api.Data;
using Practice3.Api.Endpoints;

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

var app = builder.Build();

app.UseStatusCodePages(); // an error response with no body gets a body

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

CompanyEndpoints.Map(app);
app.MapGet("/api/brreg-test", (BrregClient brreg, CancellationToken ct, int page = 0, int size = 3)
    => brreg.GetPageAsync(page, size, ct));

app.Run();