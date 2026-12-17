using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>
/// Table <c>search_documents</c> (data model section 2.4). The full-text index <c>ft_search_documents_title_search_text</c>
/// with the <c>ngram</c> parser is added by <c>migrationBuilder.Sql</c> in the migration (TECH-10); the table is never partitioned.
/// </summary>
internal sealed class SearchDocumentConfiguration : IEntityTypeConfiguration<SearchDocument>
{
    public void Configure(EntityTypeBuilder<SearchDocument> builder)
    {
        builder.ToTable("search_documents");
        builder.HasKey(document => document.Identifier);

        builder.Property(document => document.DocumentType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(document => document.Title).HasMaxLength(200).IsRequired();
        builder.Property(document => document.SearchText).HasMaxLength(1000).IsRequired();
        builder.Property(document => document.UrlPath).HasMaxLength(255).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(document => document.ImageFileName).HasMaxLength(120);
        builder.Property(document => document.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(document => new { document.DocumentType, document.EntityIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_search_documents_document_type_entity_identifier");
        builder.HasIndex(document => document.Title).HasDatabaseName("ix_search_documents_title");
        builder.HasIndex(document => document.GameIdentifier).HasDatabaseName("ix_search_documents_game_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(document => document.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_search_documents_game_identifier");
    }
}
