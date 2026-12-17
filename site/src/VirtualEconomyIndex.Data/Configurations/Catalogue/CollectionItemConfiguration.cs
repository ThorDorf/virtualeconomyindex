using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>collection_items</c> (data model section 2.1).</summary>
internal sealed class CollectionItemConfiguration : IEntityTypeConfiguration<CollectionItem>
{
    public void Configure(EntityTypeBuilder<CollectionItem> builder)
    {
        builder.ToTable("collection_items");
        builder.HasKey(collectionItem => new { collectionItem.CollectionIdentifier, collectionItem.ItemIdentifier });

        builder.HasIndex(collectionItem => collectionItem.ItemIdentifier).HasDatabaseName("ix_collection_items_item_identifier");

        builder.HasOne<Collection>()
            .WithMany(collection => collection.Items)
            .HasForeignKey(collectionItem => collectionItem.CollectionIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_collection_items_collection_identifier");
        builder.HasOne(collectionItem => collectionItem.Item)
            .WithMany()
            .HasForeignKey(collectionItem => collectionItem.ItemIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_collection_items_item_identifier");
    }
}
