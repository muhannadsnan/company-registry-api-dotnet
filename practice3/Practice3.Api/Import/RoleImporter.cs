using Microsoft.EntityFrameworkCore;
using Practice3.Api.Brreg;
using Practice3.Api.Data;

namespace Practice3.Api.Import;

public record RoleImportSummary(int Companies, int Saved, int Skipped, int NewPersons, int RemovedPersons);

public class RoleImporter(AppDbContext db, BrregClient brreg, ILogger<RoleImporter> logger)
{
    // Also how many Brreg calls run at the same time.
    private const int ChunkSize = 5;

    public async Task<RoleImportSummary> RunAsync(CancellationToken ct)
    {
        var allOrgnrs = await db.Companies.OrderBy(c => c.Orgnr).Select(c => c.Orgnr).ToListAsync(ct);
        int done = 0, saved = 0, skipped = 0, newPersons = 0;

        foreach (var chunk in allOrgnrs.Chunk(ChunkSize))
        {
            // 1. Start one Brreg call per company (no await yet: they run at the same time),
            //    then wait until all of them have answered.
            var calls = chunk.ToDictionary(orgnr => orgnr, orgnr => brreg.GetRolesAsync(orgnr, ct));
            await Task.WhenAll(calls.Values);

            var rolesByOrgnr = new Dictionary<string, IReadOnlyList<BrregRole>>();
            foreach (var (orgnr, call) in calls)
                rolesByOrgnr[orgnr] = await call;   // already finished: returns at once

            // 2. Load the persons in this chunk who already exist, in one query.
            //    The key is a tuple: (name, birth date) together.
            var names = rolesByOrgnr.Values.SelectMany(roles => roles)
                .Select(r => FullName(r.Person))
                .OfType<string>()
                .Distinct()
                .ToList();
            var persons = await db.Persons
                .Where(p => names.Contains(p.Name))
                .ToDictionaryAsync(p => (p.Name, p.BirthDate), ct);

            // 3. Map every role. A person is found, or created once, even if they sit in two companies of the chunk.
            var newRoles = new List<Role>();
            foreach (var (orgnr, brregRoles) in rolesByOrgnr)
            {
                foreach (var r in brregRoles)
                {
                    var roleType = r.Type?.Kode;
                    var name = FullName(r.Person);
                    var birthDate = r.Person?.Fodselsdato;

                    if (roleType is null)
                    {
                        skipped++;
                        continue;
                    }

                    var role = new Role { Orgnr = orgnr, RoleType = roleType, Resigned = r.Avregistrert };

                    if (r.Enhet?.Organisasjonsnummer is not null)
                    {
                        role.UnitOrgnr = r.Enhet.Organisasjonsnummer;
                        role.UnitName = string.Join(" ", r.Enhet.Navn ?? []);
                    }
                    else if (name is not null && birthDate is not null)
                    {
                        var key = (name, birthDate.Value);
                        if (!persons.TryGetValue(key, out var person))
                        {
                            person = new Person { Name = name, BirthDate = birthDate.Value };
                            persons[key] = person;
                            newPersons++;
                        }

                        // A new person has no Id yet. Setting the navigation is enough:
                        // EF inserts the person first, then the role with the new person_id.
                        role.Person = person;
                    }
                    else
                    {
                        skipped++;   // a bostyrer, or a person without a birth date
                        continue;
                    }

                    newRoles.Add(role);
                }
            }

            // 4. Replace the chunk's roles: delete the old, insert the new, all or nothing.
            //    ExecuteDeleteAsync runs at once, outside SaveChanges, so an explicit transaction ties the two together.
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Roles.Where(r => chunk.Contains(r.Orgnr)).ExecuteDeleteAsync(ct);
            db.Roles.AddRange(newRoles);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            db.ChangeTracker.Clear();

            done += chunk.Length;
            saved += newRoles.Count;
            if (done % 500 == 0 || done == allOrgnrs.Count)
                logger.LogInformation("Roles: {Done} of {Total} companies", done, allOrgnrs.Count);
        }

        // Persons with no roles left (they've left every company) are removed. One DELETE … WHERE NOT EXISTS.
        var removedPersons = await db.Persons.Where(p => !p.Roles.Any()).ExecuteDeleteAsync(ct);

        return new RoleImportSummary(done, saved, skipped, newPersons, removedPersons);
    }

    // "Ole", null, "Hansen" → "Ole Hansen". Null when there's no person or no name.
    private static string? FullName(BrregPerson? person)
    {
        var n = person?.Navn;
        if (n is null)
            return null;

        var parts = new[] { n.Fornavn, n.Mellomnavn, n.Etternavn }.Where(p => !string.IsNullOrWhiteSpace(p));
        var name = string.Join(" ", parts);
        return name.Length == 0 ? null : name;
    }
}