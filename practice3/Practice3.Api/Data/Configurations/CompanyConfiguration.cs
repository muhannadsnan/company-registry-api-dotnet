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
    }
}