using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>job_state</c> (data model section 2.6): the progress of a job between <c>/jobs/run</c> calls (TECH-4).</summary>
internal sealed class JobStateConfiguration : IEntityTypeConfiguration<JobState>
{
    public void Configure(EntityTypeBuilder<JobState> builder)
    {
        builder.ToTable("job_state");
        builder.HasKey(state => state.JobName);

        builder.Property(state => state.JobName).HasMaxLength(100).ValueGeneratedNever();
        builder.Property(state => state.SavedState).HasColumnType(CatalogueColumnTypes.Text);
        builder.Property(state => state.HasPendingWork).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(state => state.CurrentRunStartedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.LastCompletedRunStartedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.LastCompletedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.LastStepStartedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.LastStepFinishedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.LastSummary).HasMaxLength(1000);
        builder.Property(state => state.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.UpdatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
    }
}
