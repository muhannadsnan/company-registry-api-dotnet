namespace Practice3.Api.Data;

/// <summary>A person who holds roles. Brreg has no public person id, so name + birth date identify one.</summary>
public class Person
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public DateOnly BirthDate { get; set; }

    public List<Role> Roles { get; set; } = [];
}