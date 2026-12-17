using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>items</c> (data model section 2.1).</summary>
internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("items");
        builder.HasKey(item => item.Identifier);

        builder.Property(item => item.SourceKey).HasMaxLength(100).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(item => item.Description).HasColumnType(CatalogueColumnTypes.Text);
        builder.Property(item => item.ImageSourceUrl).HasMaxLength(500);
        builder.Property(item => item.ImageFileName).HasMaxLength(120);
        builder.Property(item => item.ReleasedOn).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(item => item.AttributesJson).HasColumnName("attributes").HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(item => item.UpdatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(item => item.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(item => new { item.GameIdentifier, item.SourceKey })
            .IsUnique()
            .HasDatabaseName("uq_items_game_identifier_source_key");
        builder.HasIndex(item => new { item.GameIdentifier, item.Slug })
            .IsUnique()
            .HasDatabaseName("uq_items_game_identifier_slug");
        builder.HasIndex(item => item.CategoryIdentifier).HasDatabaseName("ix_items_category_identifier");
        builder.HasIndex(item => item.ItemClassIdentifier).HasDatabaseName("ix_items_item_class_identifier");
        builder.HasIndex(item => item.RarityIdentifier).HasDatabaseName("ix_items_rarity_identifier");
        builder.HasIndex(item => item.DefaultVariantIdentifier).HasDatabaseName("ix_items_default_variant_identifier");

        builder.HasOne(item => item.Game)
            .WithMany()
            .HasForeignKey(item => item.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_items_game_identifier");
        builder.HasOne(item => item.ItemClass)
            .WithMany()
            .HasForeignKey(item => item.ItemClassIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_items_item_class_identifier");
        builder.HasOne(item => item.Category)
            .WithMany()
            .HasForeignKey(item => item.CategoryIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_items_category_identifier");
        builder.HasOne(item => item.Rarity)
            .WithMany()
            .HasForeignKey(item => item.RarityIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_items_rarity_identifier");
        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(item => item.DefaultVariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_items_default_variant_identifier");
    }
}
