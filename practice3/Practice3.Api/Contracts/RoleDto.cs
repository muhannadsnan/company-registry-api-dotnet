namespace Practice3.Api.Contracts;

// One role on a company page. The holder is a person or a unit; the other fields are null.
// A person shows the full birth date, as Brreg publishes it.
public record CompanyRoleDto(string RoleType, bool Resigned,
    long? PersonId, string? PersonName, DateOnly? BirthDate,
    string? UnitOrgnr, string? UnitName);

// A person with the companies they hold roles in.
public record PersonDto(long Id, string Name, DateOnly BirthDate, List<PersonRoleDto> Roles);

public record PersonRoleDto(string Orgnr, string CompanyName, string RoleType, bool Resigned);