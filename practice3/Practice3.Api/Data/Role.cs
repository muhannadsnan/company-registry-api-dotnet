namespace Practice3.Api.Data;

/// <summary>One role in one company: daglig leder, styreleder, revisor …</summary>
public class Role
{
    public long Id { get; set; }
    public required string Orgnr { get; set; }
    public required string RoleType { get; set; }   // DAGL, LEDE, MEDL, REVI …
    public bool Resigned { get; set; }

    // The holder is either a person or another unit (an auditing firm, a parent company), never both.
    public long? PersonId { get; set; }
    public Person? Person { get; set; }

    public string? UnitOrgnr { get; set; }
    public string? UnitName { get; set; }
    public Company? Company { get; set; }
}