using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Practice3.Tests;

// Stands in for data.brreg.no: the BrregClient's HttpClient sends here instead of the network.
// The companies and the person are made up for the tests.
public class FakeBrregHandler : HttpMessageHandler
{
    // Every path asked for. Concurrent: the role import sends five calls at the same time.
    public ConcurrentQueue<string> Requests { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.AbsolutePath; // without the query string
        Requests.Enqueue(path);

        var json = path switch
        {
            "/enhetsregisteret/api/enheter" => CompaniesPage,
            "/enhetsregisteret/api/enheter/910000004/roller" => FjordRoles,
            "/enhetsregisteret/api/enheter/910000012/roller" => KystRoles,
            _ => null,
        };

        var response = json is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound) // like Brreg for an unknown orgnr
            : new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };
        return Task.FromResult(response);
    }

    // One page: two valid companies and one with a broken orgnr (the importer rejects it).
    private const string CompaniesPage = """
        {
          "_embedded": { "enheter": [
            { "organisasjonsnummer": "910000004", "navn": "FJORD TEST AS",
              "organisasjonsform": { "kode": "AS" }, "registreringsdatoEnhetsregisteret": "2020-03-01" },
            { "organisasjonsnummer": "910000012", "navn": "KYST TEST ASA",
              "organisasjonsform": { "kode": "ASA" }, "registreringsdatoEnhetsregisteret": "2019-06-15" },
            { "organisasjonsnummer": "12345", "navn": "BROKEN ORGNR AS",
              "organisasjonsform": { "kode": "AS" } }
          ] },
          "page": { "size": 500, "totalElements": 3, "totalPages": 1, "number": 0 }
        }
        """;

    // Kari Nordmann leads FJORD; its auditor is a unit, not a person.
    private const string FjordRoles = """
        { "rollegrupper": [
          { "roller": [ { "type": { "kode": "DAGL" }, "avregistrert": false,
              "person": { "navn": { "fornavn": "Kari", "etternavn": "Nordmann" }, "fodselsdato": "1980-01-15" } } ] },
          { "roller": [ { "type": { "kode": "REVI" }, "avregistrert": false,
              "enhet": { "organisasjonsnummer": "910000020", "navn": ["REVISOR TEST AS"] } } ] }
        ] }
        """;

    // The same Kari chairs KYST: the import must find her, not create her twice.
    // A role with neither a person nor a unit (like a bostyrer) is skipped.
    private const string KystRoles = """
        { "rollegrupper": [
          { "roller": [
            { "type": { "kode": "LEDE" }, "avregistrert": false,
              "person": { "navn": { "fornavn": "Kari", "etternavn": "Nordmann" }, "fodselsdato": "1980-01-15" } },
            { "type": { "kode": "BOBE" }, "avregistrert": false }
          ] }
        ] }
        """;
}