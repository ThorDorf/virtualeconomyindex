using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>marketplace_listing_summaries</c> (data model section 2.2): the latest state per series. Its index on
/// <c>(marketplace_identifier, last_seen_at_utc)</c> uses the shortened name of convention 4.
/// </summary>
internal sealed class MarketplaceListingSummaryConfiguration : IEntityTypeConfiguration<MarketplaceListingSummary>
{
    public void Configure(EntityTypeBuilder<MarketplaceListingSummary> builder)
    {
        builder.ToTable("marketplace_listing_summaries");
        builder.HasKey(summary => new { summary.VariantIdentifier, summary.MarketplaceIdentifier });

        builder.Property(summary => summary.VariantIdentifier).ValueGeneratedNever();
        builder.Property(summary => summary.MarketplaceIdentifier).ValueGeneratedNever();
        builder.Property(summary => summary.LowestPrice).HasPrecision(18, 4);
        builder.Property(summary => summary.MedianPrice).HasPrecision(18, 4);
        builder.Property(summary => summary.HighestBuyOrderPrice).HasPrecision(18, 4);
        builder.Property(summary => summary.ListingUrl).HasMaxLength(500);
        builder.Property(summary => summary.ReportedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(summary => summary.LastChangedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(summary => summary.LastSeenAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(summary => new { summary.MarketplaceIdentifier, summary.LastSeenAtUtc })
            .HasDatabaseName("ix_marketplace_listing_summaries_marketplace_last_seen");
        builder.HasIndex(summary => summary.LastChangedAtUtc).HasDatabaseName("ix_marketplace_listing_summaries_last_changed_at_utc");

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(summary => summary.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_marketplace_listing_summaries_variant_identifier");
        builder.HasOne(summary => summary.Marketplace)
            .WithMany()
            .HasForeignKey(summary => summary.MarketplaceIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_marketplace_listing_summaries_marketplace_identifier");
    }
}
