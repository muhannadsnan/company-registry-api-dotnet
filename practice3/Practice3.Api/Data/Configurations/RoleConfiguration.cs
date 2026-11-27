using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Practice3.Api.Data.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> role)
    {
        role.Property(r => r.Orgnr).HasMaxLength(9).IsFixedLength();
        role.Property(r => r.RoleType).HasMaxLength(10);
        role.Property(r => r.UnitOrgnr).HasMaxLength(9).IsFixedLength();
        role.Property(r => r.UnitName).HasMaxLength(500);

        // Many roles per person. A person who still has roles can't be deleted.
        role.HasOne(r => r.Person)
            .WithMany(p => p.Roles)
            .HasForeignKey(r => r.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        // The "person or unit, never both" rule, enforced by the database itself.
        role.ToTable(t => t.HasCheckConstraint("ck_roles_person_or_unit",
            "(person_id IS NULL) <> (unit_orgnr IS NULL)"));

        role.HasIndex(r => r.RoleType);
    }
}