using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>
/// Table <c>marketplace_variant_mappings</c> (data model section 2.1). It declares no foreign key to
/// <c>marketplaces</c>: that table arrives in the migration <c>LaunchMarketData</c> (DAT-011), which adds the key.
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
    }
}
