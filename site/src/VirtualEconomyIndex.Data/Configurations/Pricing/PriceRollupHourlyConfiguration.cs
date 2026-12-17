using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>price_rollups_hourly</c> (data model sections 2.2 and 3): a plain, unpartitioned InnoDB table (TECH-3)
/// with no foreign keys. The time index serves the retention delete.
/// </summary>
internal sealed class PriceRollupHourlyConfiguration : IEntityTypeConfiguration<PriceRollupHourly>
{
    public void Configure(EntityTypeBuilder<PriceRollupHourly> builder)
    {
        builder.ToTable("price_rollups_hourly");
        builder.HasKey(rollup => new { rollup.VariantIdentifier, rollup.MarketplaceIdentifier, rollup.BucketStartUtc });

        builder.Property(rollup => rollup.VariantIdentifier).ValueGeneratedNever();
        builder.Property(rollup => rollup.MarketplaceIdentifier).ValueGeneratedNever();
        builder.Property(rollup => rollup.BucketStartUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(rollup => rollup.OpenPrice).HasPrecision(18, 4);
        builder.Property(rollup => rollup.HighPrice).HasPrecision(18, 4);
        builder.Property(rollup => rollup.LowPrice).HasPrecision(18, 4);
        builder.Property(rollup => rollup.ClosePrice).HasPrecision(18, 4);

        builder.HasIndex(rollup => rollup.BucketStartUtc).HasDatabaseName("ix_price_rollups_hourly_bucket_start_utc");
    }
}
