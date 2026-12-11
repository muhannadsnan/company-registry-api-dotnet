namespace Practice3.Api.Data;

public class Company
{
    public required string Orgnr { get; set; }
    public required string Name { get; set; }
    public required string OrgForm { get; set; }
    public DateOnly? RegistrationDate { get; set; }

    // An admin's own note. The import never sets it, so it survives every import.
    public string? Note { get; set; }

    // The row's version: Postgres's own xmin column, which changes on every UPDATE of the row.
    public uint Version { get; set; }

    public List<Role> Roles { get; set; } = [];
}