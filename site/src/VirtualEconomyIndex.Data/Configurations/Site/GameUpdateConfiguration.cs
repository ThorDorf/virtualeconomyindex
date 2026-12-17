using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>game_updates</c> (data model section 2.4): the record behind a release page and behind event mode.</summary>
internal sealed class GameUpdateConfiguration : IEntityTypeConfiguration<GameUpdate>
{
    public void Configure(EntityTypeBuilder<GameUpdate> builder)
    {
        builder.ToTable("game_updates");
        builder.HasKey(update => update.Identifier);

        builder.Property(update => update.UpdateType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(update => update.SourceName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(update => update.SourceKey).HasMaxLength(100).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(update => update.SourceUrl).HasMaxLength(500);
        builder.Property(update => update.Title).HasMaxLength(200).IsRequired();
        builder.Property(update => update.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(update => update.PublishedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(update => update.EndsAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(update => update.DetectedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(update => update.EventModeStartedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(update => update.EventModeEndedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(update => update.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(update => update.IndexValueBefore).HasPrecision(18, 4);
        builder.Property(update => update.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(update => new { update.GameIdentifier, update.SourceName, update.SourceKey })
            .IsUnique()
            .HasDatabaseName("uq_game_updates_game_identifier_source_name_source_key");
        builder.HasIndex(update => new { update.GameIdentifier, update.Slug })
            .IsUnique()
            .HasDatabaseName("uq_game_updates_game_identifier_slug");
        builder.HasIndex(update => new { update.GameIdentifier, update.PublishedAtUtc })
            .HasDatabaseName("ix_game_updates_game_identifier_published_at_utc");
        builder.HasIndex(update => update.ContentPageIdentifier).HasDatabaseName("ix_game_updates_content_page_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(update => update.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_game_updates_game_identifier");
        builder.HasOne(update => update.ContentPage)
            .WithMany()
            .HasForeignKey(update => update.ContentPageIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_game_updates_content_page_identifier");
    }
}
