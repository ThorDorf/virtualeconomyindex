using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Configurations.Indexes;

/// <summary>
/// Table <c>index_values</c> (data model section 2.3): hourly values and daily closes of an index. The granularity
/// column is 16 characters long (DAT-011 step 1).
/// </summary>
internal sealed class IndexValueConfiguration : IEntityTypeConfiguration<IndexValue>
{
    private const int GranularityLength = 16;

    public void Configure(EntityTypeBuilder<IndexValue> builder)
    {
        builder.ToTable("index_values");
        builder.HasKey(value => new { value.IndexIdentifier, value.Granularity, value.PeriodStartUtc });

        builder.Property(value => value.IndexIdentifier).ValueGeneratedNever();
        builder.Property(value => value.Granularity).HasConversion<string>().HasMaxLength(GranularityLength).IsRequired();
        builder.Property(value => value.PeriodStartUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(value => value.Value).HasPrecision(18, 4);
        builder.Property(value => value.OpenValue).HasPrecision(18, 4);
        builder.Property(value => value.HighValue).HasPrecision(18, 4);
        builder.Property(value => value.LowValue).HasPrecision(18, 4);
        builder.Property(value => value.CoveragePercent).HasPrecision(5, 2);
        builder.Property(value => value.IsFinal).HasColumnType(CatalogueColumnTypes.Boolean);

        builder.HasOne<MarketIndex>()
            .WithMany()
            .HasForeignKey(value => value.IndexIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_index_values_index_identifier");
    }
}
