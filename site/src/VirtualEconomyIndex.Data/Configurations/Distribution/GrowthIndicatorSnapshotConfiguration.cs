using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>growth_indicator_snapshots</c> (data model section 2.8): the weekly growth dashboard.</summary>
internal sealed class GrowthIndicatorSnapshotConfiguration : IEntityTypeConfiguration<GrowthIndicatorSnapshot>
{
    public void Configure(EntityTypeBuilder<GrowthIndicatorSnapshot> builder)
    {
        builder.ToTable("growth_indicator_snapshots");
        builder.HasKey(snapshot => new { snapshot.WeekStartDate, snapshot.IndicatorKey });

        builder.Property(snapshot => snapshot.WeekStartDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(snapshot => snapshot.IndicatorKey).HasMaxLength(64).IsRequired().ValueGeneratedNever();
        builder.Property(snapshot => snapshot.Value).HasPrecision(20, 4);
        builder.Property(snapshot => snapshot.TargetValue).HasPrecision(20, 4);
        builder.Property(snapshot => snapshot.SourceName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(snapshot => snapshot.ReviewSignal).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
    }
}
