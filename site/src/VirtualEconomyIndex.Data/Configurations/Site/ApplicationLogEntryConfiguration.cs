using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>
/// Table <c>application_log</c> (data model section 2.6, architecture section 9.7). <c>job_run_identifier</c> has no
/// foreign key: a log row outlives or precedes its job run.
/// </summary>
internal sealed class ApplicationLogEntryConfiguration : IEntityTypeConfiguration<ApplicationLogEntry>
{
    public void Configure(EntityTypeBuilder<ApplicationLogEntry> builder)
    {
        builder.ToTable("application_log");
        builder.HasKey(entry => entry.Identifier);

        builder.Property(entry => entry.LoggedAtUtc).HasColumnType("datetime(6)");
        builder.Property(entry => entry.Level).HasMaxLength(16).IsRequired();
        builder.Property(entry => entry.Category).HasMaxLength(200).IsRequired();
        builder.Property(entry => entry.Message).HasColumnType(CatalogueColumnTypes.Text).IsRequired();
        builder.Property(entry => entry.ExceptionText).HasColumnType(CatalogueColumnTypes.Text);
        builder.Property(entry => entry.TraceIdentifier).HasMaxLength(100);
        builder.Property(entry => entry.JobName).HasMaxLength(100);
        builder.Property(entry => entry.ConnectorName).HasMaxLength(100);

        builder.HasIndex(entry => entry.LoggedAtUtc).HasDatabaseName("ix_application_log_logged_at_utc");
    }
}
