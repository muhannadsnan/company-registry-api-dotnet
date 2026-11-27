using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Practice3.Api.Data.Configurations;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> person)
    {
        person.Property(p => p.Name).HasMaxLength(300);

        // One row per person: the database refuses a second "Ole Hansen, 1970-05-12".
        person.HasIndex(p => new { p.Name, p.BirthDate }).IsUnique();
    }
}