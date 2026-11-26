using Microsoft.EntityFrameworkCore;
using Practice3.Api.Brreg;
using Practice3.Api.Data;
using Practice3.Api.Domain;

namespace Practice3.Api.Import;

public record ImportSummary(int Read, int Inserted, int Updated, int Unchanged, int Rejected);

public class CompanyImporter(AppDbContext db, BrregClient brreg, ILogger<CompanyImporter> logger)
{
    private const int PageSize = 500;

    public async Task<ImportSummary> RunAsync(CancellationToken ct)
    {
        int read = 0, inserted = 0, updated = 0, unchanged = 0, rejected = 0;

        for (var page = 0; ; page++)
        {
            // Brreg's search API refuses to page past 10k rows
            if ((page + 1) * PageSize > 10_000)
                break;

            var result = await brreg.GetPageAsync(page, PageSize, ct);
            var items = result.Embedded?.Enheter ?? [];
            read += items.Count;

            // 1. Validate: only clean rows go further
            var validList = new List<BrregEnhet>();
            foreach (var item in items)
            {
                if (Orgnr.IsValid(item.Organisasjonsnummer)
                    && !string.IsNullOrWhiteSpace(item.Navn)
                    && !string.IsNullOrWhiteSpace(item.Organisasjonsform?.Kode))
                {
                    validList.Add(item);
                }
                else
                {
                    rejected++;
                    logger.LogWarning("Rejected {Orgnr} ({Name})", item.Organisasjonsnummer, item.Navn);
                }
            }

            // 2. Load the companies on this page that already exist, in one query
            var orgNumbers = validList.Select(i => i.Organisasjonsnummer!).ToList();
            var existingOrgs = await db.Companies
                .Where(c => orgNumbers.Contains(c.Orgnr))
                .ToDictionaryAsync(c => c.Orgnr, ct);

            // 3. Upsert: update the existing, insert the new
            foreach (var validItem in validList)
            {
                if (existingOrgs.TryGetValue(validItem.Organisasjonsnummer!, out var company))
                {
                    company.Name = validItem.Navn!;
                    company.OrgForm = validItem.Organisasjonsform!.Kode!;
                    company.RegistrationDate = validItem.RegistreringsdatoEnhetsregisteret;

                    // EF compares with the snapshot it took when loading: Modified only if a value changed
                    if (db.Entry(company).State == EntityState.Modified)
                        updated++;
                    else
                        unchanged++;
                }
                else
                {
                    db.Companies.Add(new Company
                    {
                        Orgnr = validItem.Organisasjonsnummer!,
                        Name = validItem.Navn!,
                        OrgForm = validItem.Organisasjonsform!.Kode!,
                        RegistrationDate = validItem.RegistreringsdatoEnhetsregisteret
                    });
                    inserted++;
                }
            }

            // 4. Save this page in one transaction, then forget the tracked objects
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            logger.LogInformation("Imported page {Page} of {TotalPages}", page + 1, result.Page.TotalPages);

            if (page + 1 >= result.Page.TotalPages)
                break;
        }

        return new ImportSummary(read, inserted, updated, unchanged, rejected);
    }
}