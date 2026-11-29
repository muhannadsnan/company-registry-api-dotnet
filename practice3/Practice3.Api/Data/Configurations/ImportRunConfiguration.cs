using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Practice3.Api.Data.Configurations;

public class ImportRunConfiguration : IEntityTypeConfiguration<ImportRun>
{
    public void Configure(EntityTypeBuilder<ImportRun> run)
    {
        // Store the enum as text ('Queued'), not a number (0): readable in psql, safe if the enum is reordered.
        run.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        // "00-<32 hex trace id>-<16 hex span id>-<2 hex flags>" = 55 characters
        run.Property(r => r.TraceParent).HasMaxLength(55);
    }
}