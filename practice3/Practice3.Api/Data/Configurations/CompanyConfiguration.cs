using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Practice3.Api.Data.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> company)
    {
        company.HasKey(c => c.Orgnr);
        company.Property(c => c.Orgnr).HasMaxLength(9).IsFixedLength(); // char(9)
        company.Property(c => c.Name).HasMaxLength(500);
        company.Property(c => c.OrgForm).HasMaxLength(10);
        company.Property(c => c.Note).HasMaxLength(2000);

        // A concurrency token: EF adds "AND xmin = <the version read>" to every UPDATE of a company.
        // xmin is a system column that every Postgres row already has, so no column is added.
        company.Property(c => c.Version).IsRowVersion();

        // Many roles per company. Deleting a company deletes its roles.
        company.HasMany(c => c.Roles)
            .WithOne(r => r.Company)
            .HasForeignKey(r => r.Orgnr);   // required FK → cascade delete is already the default
    }
}