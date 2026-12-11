using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Practice3.Api.Auth;
using Practice3.Api.Brreg;
using Practice3.Api.Contracts;
using Practice3.Api.Data;
using Practice3.Api.Import;

namespace Practice3.Tests;

[Collection(ApiCollection.Name)]
public class ImportTests(ApiFactory factory)
{
    [Fact]
    public async Task Company_import_saves_the_valid_companies_and_rejects_the_broken_one()
    {
        using var scope = factory.Services.CreateScope();
        var importer = scope.ServiceProvider.GetRequiredService<CompanyImporter>();

        var summary = await importer.RunAsync(CancellationToken.None);

        Assert.Equal(3, summary.Read);
        Assert.Equal(1, summary.Rejected);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var names = await db.Companies
            .Where(c => c.Orgnr == "910000004" || c.Orgnr == "910000012")
            .OrderBy(c => c.Orgnr)
            .Select(c => c.Name)
            .ToListAsync();
        Assert.Equal(["FJORD TEST AS", "KYST TEST ASA"], names);
    }

    [Fact]
    public async Task Role_import_finds_a_person_in_two_companies_once()
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CompanyImporter>().RunAsync(CancellationToken.None);

        await scope.ServiceProvider.GetRequiredService<RoleImporter>().RunAsync(CancellationToken.None);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var kari = await db.Persons
            .Where(p => p.Name == "Kari Nordmann")
            .Select(p => new { p.BirthDate, Roles = p.Roles.Select(r => r.RoleType).OrderBy(t => t).ToList() })
            .SingleAsync(); // one person, not two
        Assert.Equal(new DateOnly(1980, 1, 15), kari.BirthDate);
        Assert.Equal(["DAGL", "LEDE"], kari.Roles);

        var auditor = await db.Roles.SingleAsync(r => r.Orgnr == "910000004" && r.RoleType == "REVI");
        Assert.Equal("REVISOR TEST AS", auditor.UnitName);
        Assert.Contains("/enhetsregisteret/api/enheter/910000012/roller", factory.Brreg.Requests);
    }

    [Fact]
    public async Task Posted_import_runs_in_the_worker_until_Succeeded()
    {
        var admin = await factory.CreateClientWithScopesAsync($"{Scopes.Read} {Scopes.Import}");

        var response = await admin.PostAsync("/api/imports", null);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        // The worker runs in the background, so poll the Location, like a real client: at most 10 s.
        ImportRunDto? run = null;
        for (var i = 0; i < 50; i++)
        {
            run = await admin.GetFromJsonAsync<ImportRunDto>(response.Headers.Location);
            if (run!.Status is "Succeeded" or "Failed")
                break;
            await Task.Delay(200);
        }

        Assert.Equal("Succeeded", run!.Status);
        Assert.Equal(3, run.Read);
        Assert.Equal(1, run.Rejected);
        Assert.Equal(3, run.RolesSaved); // DAGL + REVI at FJORD, LEDE at KYST; the BOBE without a holder is skipped
        Assert.NotNull(run.TraceId);
    }

    [Fact]
    public async Task A_failed_save_ends_the_run_as_Failed_not_stuck_in_Running()
    {
        // The same API with a Brreg whose company name is too long for its column (500): the importer's save
        // fails, as it would on a concurrency conflict. A run left Running would block every later import (409).
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddHttpClient<BrregClient>().ConfigurePrimaryHttpMessageHandler(() => new TooLongNameBrreg())));

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var run = new ImportRun { Status = ImportStatus.Queued, QueuedAt = DateTimeOffset.UtcNow };
        db.ImportRuns.Add(run);
        await db.SaveChangesAsync();

        var processor = scope.ServiceProvider.GetRequiredService<ImportRunProcessor>();
        await processor.ProcessAsync(run.Id, CancellationToken.None);

        var saved = await db.ImportRuns.AsNoTracking().SingleAsync(r => r.Id == run.Id);
        Assert.Equal(ImportStatus.Failed, saved.Status);
        Assert.NotNull(saved.Error);
    }

    // One company with a 501-character name.
    private class TooLongNameBrreg : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var json = $$"""
                { "_embedded": { "enheter": [
                    { "organisasjonsnummer": "912345629", "navn": "{{new string('A', 501)}}",
                      "organisasjonsform": { "kode": "AS" } } ] },
                  "page": { "size": 500, "totalElements": 1, "totalPages": 1, "number": 0 } }
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }
}
