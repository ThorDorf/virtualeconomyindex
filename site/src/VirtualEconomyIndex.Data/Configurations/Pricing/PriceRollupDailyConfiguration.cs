using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>price_rollups_daily</c> (data model sections 2.2 and 3): a plain, unpartitioned InnoDB table (TECH-3)
/// with no foreign keys. Rows are kept forever.
/// </summary>
internal sealed class PriceRollupDailyConfiguration : IEntityTypeConfiguration<PriceRollupDaily>
{
    public void Configure(EntityTypeBuilder<PriceRollupDaily> builder)
    {
        builder.ToTable("price_rollups_daily");
        builder.HasKey(rollup => new { rollup.VariantIdentifier, rollup.MarketplaceIdentifier, rollup.BucketDate });

        builder.Property(rollup => rollup.VariantIdentifier).ValueGeneratedNever();
        builder.Property(rollup => rollup.MarketplaceIdentifier).ValueGeneratedNever();
        builder.Property(rollup => rollup.BucketDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(rollup => rollup.OpenPrice).HasPrecision(18, 4);
        builder.Property(rollup => rollup.HighPrice).HasPrecision(18, 4);
        builder.Property(rollup => rollup.LowPrice).HasPrecision(18, 4);
        builder.Property(rollup => rollup.ClosePrice).HasPrecision(18, 4);

        builder.HasIndex(rollup => rollup.BucketDate).HasDatabaseName("ix_price_rollups_daily_bucket_date");
    }
}
