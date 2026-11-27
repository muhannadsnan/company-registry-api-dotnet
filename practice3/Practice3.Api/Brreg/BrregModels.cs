using System.Text.Json.Serialization;

namespace Practice3.Api.Brreg;

public record BrregPage([property: JsonPropertyName("_embedded")] BrregEmbedded? Embedded,
    BrregPageInfo Page);

public record BrregEmbedded(IReadOnlyList<BrregEnhet> Enheter);

public record BrregPageInfo(int Size, int TotalElements, int TotalPages, int Number);

public record BrregEnhet(string? Organisasjonsnummer, string? Navn,
    BrregOrgForm? Organisasjonsform, DateOnly? RegistreringsdatoEnhetsregisteret);

public record BrregOrgForm(string? Kode);

// GET enhetsregisteret/api/enheter/{orgnr}/roller: roles come in groups (daglig leder, styre, revisor …).
public record BrregRoles(IReadOnlyList<BrregRoleGroup>? Rollegrupper);

public record BrregRoleGroup(IReadOnlyList<BrregRole>? Roller);

// The holder is a person or a unit (Enhet). A bostyrer has neither, so the importer skips it.
public record BrregRole(BrregRoleType? Type, BrregPerson? Person, BrregRoleUnit? Enhet, bool Avregistrert);

public record BrregRoleType(string? Kode);

public record BrregPerson(BrregPersonName? Navn, DateOnly? Fodselsdato);

public record BrregPersonName(string? Fornavn, string? Mellomnavn, string? Etternavn);

public record BrregRoleUnit(string? Organisasjonsnummer, IReadOnlyList<string>? Navn);