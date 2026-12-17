using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>reference_price_hourly</c> (data model sections 2.2 and 3): a plain, unpartitioned InnoDB table (TECH-3)
/// with no foreign keys. The time index on <c>bucket_start_utc</c> serves the retention delete (data model section 2.2).
/// </summary>
internal sealed class ReferencePriceHourlyConfiguration : IEntityTypeConfiguration<ReferencePriceHourly>
{
    public void Configure(EntityTypeBuilder<ReferencePriceHourly> builder)
    {
        builder.ToTable("reference_price_hourly");
        builder.HasKey(snapshot => new { snapshot.VariantIdentifier, snapshot.BucketStartUtc });

        builder.Property(snapshot => snapshot.VariantIdentifier).ValueGeneratedNever();
        builder.Property(snapshot => snapshot.BucketStartUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(snapshot => snapshot.Price).HasPrecision(18, 4);
        builder.Property(snapshot => snapshot.MarketplaceCount).HasColumnType("tinyint");

        builder.HasIndex(snapshot => snapshot.BucketStartUtc).HasDatabaseName("ix_reference_price_hourly_bucket_start_utc");
    }
}
