using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>reference_price_daily</c> (data model section 2.2): one row per variant per day with a price. It is not one
/// of the four high-volume tables of data model section 3, so it keeps its foreign key to the variant.
/// </summary>
internal sealed class ReferencePriceDailyConfiguration : IEntityTypeConfiguration<ReferencePriceDaily>
{
    public void Configure(EntityTypeBuilder<ReferencePriceDaily> builder)
    {
        builder.ToTable("reference_price_daily");
        builder.HasKey(daily => new { daily.VariantIdentifier, daily.PriceDate });

        builder.Property(daily => daily.VariantIdentifier).ValueGeneratedNever();
        builder.Property(daily => daily.PriceDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(daily => daily.OpenPrice).HasPrecision(18, 4);
        builder.Property(daily => daily.HighPrice).HasPrecision(18, 4);
        builder.Property(daily => daily.LowPrice).HasPrecision(18, 4);
        builder.Property(daily => daily.ClosePrice).HasPrecision(18, 4);
        builder.Property(daily => daily.MarketplaceCount).HasColumnType("tinyint");
        builder.Property(daily => daily.ListedValue).HasPrecision(20, 4);
        builder.Property(daily => daily.HistoryBasis).HasConversion<string>().HasMaxLength(16).IsRequired().HasDefaultValue(HistoryBasis.Archive);

        builder.HasIndex(daily => daily.PriceDate).HasDatabaseName("ix_reference_price_daily_price_date");

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(daily => daily.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_reference_price_daily_variant_identifier");
    }
}
