using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Configurations.SourceHistory;

/// <summary>Table <c>source_sales_statistics</c> (task DAT-088): the latest window statistics per variant, source and window.</summary>
internal sealed class SourceSalesStatisticConfiguration : IEntityTypeConfiguration<SourceSalesStatistic>
{
    public void Configure(EntityTypeBuilder<SourceSalesStatistic> builder)
    {
        builder.ToTable("source_sales_statistics");
        builder.HasKey(statistic => new { statistic.VariantIdentifier, statistic.SourceName, statistic.WindowDays });

        builder.Property(statistic => statistic.VariantIdentifier).ValueGeneratedNever();
        builder.Property(statistic => statistic.SourceName).HasMaxLength(50).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(statistic => statistic.WindowDays).ValueGeneratedNever();
        builder.Property(statistic => statistic.MinimumPrice).HasPrecision(18, 4);
        builder.Property(statistic => statistic.MaximumPrice).HasPrecision(18, 4);
        builder.Property(statistic => statistic.AveragePrice).HasPrecision(18, 4);
        builder.Property(statistic => statistic.MedianPrice).HasPrecision(18, 4);
        builder.Property(statistic => statistic.Volume).IsRequired();
        builder.Property(statistic => statistic.CurrencyCode).HasColumnType("char(3)").HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(statistic => statistic.ObservedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime).IsRequired();

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(statistic => statistic.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_source_sales_statistics_variant_identifier");
    }
}
