using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>item_categories</c>, the URL tree of category pages (data model section 2.1).</summary>
internal sealed class ItemCategoryConfiguration : IEntityTypeConfiguration<ItemCategory>
{
    public void Configure(EntityTypeBuilder<ItemCategory> builder)
    {
        builder.ToTable("item_categories");
        builder.HasKey(category => category.Identifier);

        builder.Property(category => category.Path).HasMaxLength(161).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(category => category.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(category => category.Name).HasMaxLength(100).IsRequired();
        builder.Property(category => category.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(category => new { category.GameIdentifier, category.Path })
            .IsUnique()
            .HasDatabaseName("uq_item_categories_game_identifier_path");
        builder.HasIndex(category => category.ParentCategoryIdentifier).HasDatabaseName("ix_item_categories_parent_category_identifier");
        builder.HasIndex(category => category.ItemClassIdentifier).HasDatabaseName("ix_item_categories_item_class_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(category => category.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_item_categories_game_identifier");
        builder.HasOne(category => category.ParentCategory)
            .WithMany()
            .HasForeignKey(category => category.ParentCategoryIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_item_categories_parent_category_identifier");
        builder.HasOne<ItemClass>()
            .WithMany()
            .HasForeignKey(category => category.ItemClassIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_item_categories_item_class_identifier");
    }
}
