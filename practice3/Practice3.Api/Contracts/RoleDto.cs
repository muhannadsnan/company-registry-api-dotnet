namespace Practice3.Api.Contracts;

// One role on a company page. The holder is a person or a unit; the other fields are null.
// A person shows only the birth year: the site is public, and the year is enough to tell two
// people with the same name apart. The full date stays in the database.
public record CompanyRoleDto(string RoleType, bool Resigned,
    long? PersonId, string? PersonName, int? BirthYear,
    string? UnitOrgnr, string? UnitName);

// A person with the companies they hold roles in.
public record PersonDto(long Id, string Name, int BirthYear, List<PersonRoleDto> Roles);

public record PersonRoleDto(string Orgnr, string CompanyName, string RoleType, bool Resigned);