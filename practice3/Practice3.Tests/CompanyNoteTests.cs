using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;
using Practice3.Api.Data;

namespace Practice3.Tests;

[Collection(ApiCollection.Name)]
public class CompanyNoteTests(ApiFactory factory)
{
    [Fact]
    public async Task An_admin_saves_a_note_and_a_reader_can_only_read_it()
    {
        await AddCompanyAsync("912345602");
        var admin = await factory.CreateClientWithScopesAsync($"{Scopes.Read} {Scopes.Import}");
        var reader = await factory.CreateClientWithScopesAsync(Scopes.Read);

        var byReader = await reader.PutAsJsonAsync("/api/companies/912345602/note", new UpdateNoteRequest("Hello"));
        var byAdmin = await admin.PutAsJsonAsync("/api/companies/912345602/note", new UpdateNoteRequest("Call on Monday"));
        var note = await reader.GetFromJsonAsync<CompanyNoteDto>("/api/companies/912345602/note");

        Assert.Equal(HttpStatusCode.Forbidden, byReader.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
        Assert.Equal("Call on Monday", note!.Note);
    }

    private async Task AddCompanyAsync(string orgnr)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Companies.Add(new Company { Orgnr = orgnr, Name = "NOTE TEST AS", OrgForm = "AS" });
        await db.SaveChangesAsync();
    }
}
