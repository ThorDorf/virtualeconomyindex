using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>job_runs</c> (data model section 2.6): one row per job step.</summary>
internal sealed class JobRunConfiguration : IEntityTypeConfiguration<JobRun>
{
    public void Configure(EntityTypeBuilder<JobRun> builder)
    {
        builder.ToTable("job_runs");
        builder.HasKey(run => run.Identifier);

        builder.Property(run => run.JobName).HasMaxLength(100).IsRequired();
        builder.Property(run => run.StartedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(run => run.FinishedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(run => run.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(run => run.Summary).HasMaxLength(1000);
        builder.Property(run => run.ErrorText).HasColumnType(CatalogueColumnTypes.Text);
        builder.Property(run => run.HostName).HasMaxLength(100).IsRequired();
        builder.Property(run => run.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(run => new { run.JobName, run.StartedAtUtc }).HasDatabaseName("ix_job_runs_job_name_started_at_utc");
    }
}
