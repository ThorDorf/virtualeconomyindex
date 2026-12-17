using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>
/// Table <c>marketplace_variant_mappings</c> (data model section 2.1). The foreign key to <c>marketplaces</c> arrived
/// with that table in the migration <c>LaunchMarketData</c> (DAT-011 step 3); the primary key, which starts with
/// <c>marketplace_identifier</c>, backs it.
/// </summary>
internal sealed class MarketplaceVariantMappingConfiguration : IEntityTypeConfiguration<MarketplaceVariantMapping>
{
    public void Configure(EntityTypeBuilder<MarketplaceVariantMapping> builder)
    {
        builder.ToTable("marketplace_variant_mappings");
        builder.HasKey(mapping => new { mapping.MarketplaceIdentifier, mapping.ExternalItemIdentifier });

        builder.Property(mapping => mapping.MarketplaceIdentifier).ValueGeneratedNever();
        builder.Property(mapping => mapping.ExternalItemIdentifier).HasMaxLength(100).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);

        builder.HasIndex(mapping => mapping.VariantIdentifier).HasDatabaseName("ix_marketplace_variant_mappings_variant_identifier");

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(mapping => mapping.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_marketplace_variant_mappings_variant_identifier");
        builder.HasOne<Marketplace>()
            .WithMany()
            .HasForeignKey(mapping => mapping.MarketplaceIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_marketplace_variant_mappings_marketplace_identifier");
    }
}
