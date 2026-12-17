using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>
/// Table <c>slugs</c>, the registry of every slug ever issued (data model sections 2.4 and 4). <c>entity_identifier</c>
/// names rows of several tables, so it has no foreign key (convention 4).
/// </summary>
internal sealed class SlugRecordConfiguration : IEntityTypeConfiguration<SlugRecord>
{
    public void Configure(EntityTypeBuilder<SlugRecord> builder)
    {
        builder.ToTable("slugs");
        builder.HasKey(slug => slug.Identifier);

        builder.Property(slug => slug.ScopeKey).HasMaxLength(120).IsRequired();
        builder.Property(slug => slug.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(slug => slug.EntityType).HasMaxLength(32).IsRequired();
        builder.Property(slug => slug.IsCurrent).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(slug => slug.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(slug => new { slug.ScopeKey, slug.Slug })
            .IsUnique()
            .HasDatabaseName("uq_slugs_scope_key_slug");
        builder.HasIndex(slug => new { slug.EntityType, slug.EntityIdentifier })
            .HasDatabaseName("ix_slugs_entity_type_entity_identifier");
    }
}
