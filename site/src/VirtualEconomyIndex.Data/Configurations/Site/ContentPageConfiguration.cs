using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>content_pages</c> (data model section 2.4): metadata of the Markdown files in <c>/content</c>.</summary>
internal sealed class ContentPageConfiguration : IEntityTypeConfiguration<ContentPage>
{
    public void Configure(EntityTypeBuilder<ContentPage> builder)
    {
        builder.ToTable("content_pages");
        builder.HasKey(page => page.Identifier);

        builder.Property(page => page.ContentType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(page => page.SourcePath).HasMaxLength(255).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(page => page.UrlPath).HasMaxLength(255).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(page => page.Title).HasMaxLength(200).IsRequired();
        builder.Property(page => page.Description).HasMaxLength(320).IsRequired();
        builder.Property(page => page.AuthorSlug).HasMaxLength(80);
        builder.Property(page => page.RelatedEntityType).HasMaxLength(CatalogueColumnTypes.EnumerationLength);
        builder.Property(page => page.PublishedOn).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(page => page.UpdatedOn).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(page => page.IsDraft).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(page => page.ContentHash).HasColumnType("char(64)").IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(page => page.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(page => page.SourcePath).IsUnique().HasDatabaseName("uq_content_pages_source_path");
        builder.HasIndex(page => page.UrlPath).IsUnique().HasDatabaseName("uq_content_pages_url_path");
        builder.HasIndex(page => page.GameIdentifier).HasDatabaseName("ix_content_pages_game_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(page => page.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_content_pages_game_identifier");
    }
}
