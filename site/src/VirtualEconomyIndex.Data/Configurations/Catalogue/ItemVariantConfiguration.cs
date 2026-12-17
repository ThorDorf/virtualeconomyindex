using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>item_variants</c> (data model section 2.1).</summary>
internal sealed class ItemVariantConfiguration : IEntityTypeConfiguration<ItemVariant>
{
    public void Configure(EntityTypeBuilder<ItemVariant> builder)
    {
        builder.ToTable("item_variants");
        builder.HasKey(variant => variant.Identifier);

        builder.Property(variant => variant.MarketHashName).HasMaxLength(255).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(variant => variant.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(variant => variant.Label).HasMaxLength(100).IsRequired();
        builder.Property(variant => variant.SupplySource).HasMaxLength(100);
        builder.Property(variant => variant.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(variant => variant.AttributesJson).HasColumnName("attributes").HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(variant => variant.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(variant => new { variant.ItemIdentifier, variant.Slug })
            .IsUnique()
            .HasDatabaseName("uq_item_variants_item_identifier_slug");
        builder.HasIndex(variant => new { variant.GameIdentifier, variant.MarketHashName })
            .IsUnique()
            .HasDatabaseName("uq_item_variants_game_identifier_market_hash_name");

        builder.HasOne(variant => variant.Item)
            .WithMany(item => item.Variants)
            .HasForeignKey(variant => variant.ItemIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_item_variants_item_identifier");
        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(variant => variant.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_item_variants_game_identifier");
    }
}
