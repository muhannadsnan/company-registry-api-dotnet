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
        var read = await reader.GetFromJsonAsync<CompanyNoteDto>("/api/companies/912345602/note");

        var byReader = await reader.PutAsJsonAsync("/api/companies/912345602/note",
            new UpdateNoteRequest("Hello", read!.Version));
        var byAdmin = await admin.PutAsJsonAsync("/api/companies/912345602/note",
            new UpdateNoteRequest("Call on Monday", read.Version));
        var note = await reader.GetFromJsonAsync<CompanyNoteDto>("/api/companies/912345602/note");

        Assert.Equal(HttpStatusCode.Forbidden, byReader.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
        Assert.Equal("Call on Monday", note!.Note);
    }

    [Fact]
    public async Task A_save_based_on_an_old_read_is_409_and_changes_nothing()
    {
        await AddCompanyAsync("912345610");
        var admin = await factory.CreateClientWithScopesAsync($"{Scopes.Read} {Scopes.Import}");
        const string url = "/api/companies/912345610/note";

        // Two admins read the same version. The first saves; the second saves on top of the same read.
        var read = await admin.GetFromJsonAsync<CompanyNoteDto>(url);
        var first = await admin.PutAsJsonAsync(url, new UpdateNoteRequest("Call on Monday", read!.Version));
        var second = await admin.PutAsJsonAsync(url, new UpdateNoteRequest("Invoice sent", read.Version));

        var saved = await first.Content.ReadFromJsonAsync<CompanyNoteDto>();
        var now = await admin.GetFromJsonAsync<CompanyNoteDto>(url);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Call on Monday", now!.Note);     // the first save wasn't overwritten
        Assert.Equal(now.Version, saved!.Version);     // the 200 gave the new version, for the next save
        Assert.NotEqual(read.Version, now.Version);    // every save moves the version on
    }

    private async Task AddCompanyAsync(string orgnr)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Companies.Add(new Company { Orgnr = orgnr, Name = "NOTE TEST AS", OrgForm = "AS" });
        await db.SaveChangesAsync();
    }
}
