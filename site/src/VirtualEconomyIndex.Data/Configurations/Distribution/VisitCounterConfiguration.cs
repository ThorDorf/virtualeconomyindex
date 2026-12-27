using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>visit_counters</c> (data model section 2.8): one number per day and source; no other column.</summary>
internal sealed class VisitCounterConfiguration : IEntityTypeConfiguration<VisitCounter>
{
    public void Configure(EntityTypeBuilder<VisitCounter> builder)
    {
        builder.ToTable("visit_counters");
        builder.HasKey(counter => new { counter.VisitDate, counter.SourceKey });

        builder.Property(counter => counter.VisitDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(counter => counter.SourceKey).HasMaxLength(255).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(counter => counter.VisitCount).IsRequired();
    }
}
