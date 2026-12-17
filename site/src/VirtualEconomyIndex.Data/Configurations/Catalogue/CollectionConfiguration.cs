using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>collections</c> (data model section 2.1).</summary>
internal sealed class CollectionConfiguration : IEntityTypeConfiguration<Collection>
{
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.ToTable("collections");
        builder.HasKey(collection => collection.Identifier);

        builder.Property(collection => collection.SourceKey).HasMaxLength(100).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(collection => collection.Name).HasMaxLength(200).IsRequired();
        builder.Property(collection => collection.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(collection => collection.ImageSourceUrl).HasMaxLength(500);
        builder.Property(collection => collection.ReleasedOn).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(collection => collection.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(collection => new { collection.GameIdentifier, collection.SourceKey })
            .IsUnique()
            .HasDatabaseName("uq_collections_game_identifier_source_key");
        builder.HasIndex(collection => new { collection.GameIdentifier, collection.Slug })
            .IsUnique()
            .HasDatabaseName("uq_collections_game_identifier_slug");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(collection => collection.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_collections_game_identifier");
    }
}
