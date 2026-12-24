using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>Table <c>reference_prices</c> (data model section 2.2): one neutral price per variant.</summary>
internal sealed class ReferencePriceConfiguration : IEntityTypeConfiguration<ReferencePrice>
{
    public void Configure(EntityTypeBuilder<ReferencePrice> builder)
    {
        builder.ToTable("reference_prices");
        builder.HasKey(referencePrice => referencePrice.VariantIdentifier);

        builder.Property(referencePrice => referencePrice.VariantIdentifier).ValueGeneratedNever();
        builder.Property(referencePrice => referencePrice.Price).HasPrecision(18, 4);
        builder.Property(referencePrice => referencePrice.IsFromSales).HasDefaultValue(false);
        builder.Property(referencePrice => referencePrice.LowestPrice).HasPrecision(18, 4);
        builder.Property(referencePrice => referencePrice.HighestPrice).HasPrecision(18, 4);
        builder.Property(referencePrice => referencePrice.MarketplaceCount).HasColumnType("tinyint");
        builder.Property(referencePrice => referencePrice.SpreadPercent).HasPrecision(9, 4);
        builder.Property(referencePrice => referencePrice.ListedValue).HasPrecision(20, 4);
        builder.Property(referencePrice => referencePrice.ChangePercent24Hours).HasPrecision(9, 4);
        builder.Property(referencePrice => referencePrice.ChangePercent7Days).HasPrecision(9, 4);
        builder.Property(referencePrice => referencePrice.ChangePercent30Days).HasPrecision(9, 4);
        builder.Property(referencePrice => referencePrice.LiquidityScore).HasColumnType("tinyint");
        builder.Property(referencePrice => referencePrice.PriceChangedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(referencePrice => referencePrice.CalculatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(referencePrice => referencePrice.LowestMarketplaceIdentifier)
            .HasDatabaseName("ix_reference_prices_lowest_marketplace_identifier");

        builder.HasOne<ItemVariant>()
            .WithOne()
            .HasForeignKey<ReferencePrice>(referencePrice => referencePrice.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_reference_prices_variant_identifier");
        builder.HasOne(referencePrice => referencePrice.LowestMarketplace)
            .WithMany()
            .HasForeignKey(referencePrice => referencePrice.LowestMarketplaceIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_reference_prices_lowest_marketplace_identifier");
    }
}
