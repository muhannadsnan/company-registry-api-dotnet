using Practice3.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // the standard JSON error format (RFC 9110)

var app = builder.Build();

app.UseStatusCodePages(); // an error response with no body gets a body

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

CompanyEndpoints.Map(app);

app.Run();