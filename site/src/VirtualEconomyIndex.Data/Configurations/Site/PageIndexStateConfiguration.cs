using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>page_index_states</c> (data model section 2.4): one row per programmatic or editorial page (SEO-2).</summary>
internal sealed class PageIndexStateConfiguration : IEntityTypeConfiguration<PageIndexState>
{
    public void Configure(EntityTypeBuilder<PageIndexState> builder)
    {
        builder.ToTable("page_index_states");
        builder.HasKey(state => state.Identifier);

        builder.Property(state => state.PageType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(state => state.UrlPath).HasMaxLength(255).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(state => state.State).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(state => state.PassesDataQuality).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(state => state.DataQualityReason).HasMaxLength(200);
        builder.Property(state => state.DemandScore).HasPrecision(7, 6);
        builder.Property(state => state.DemandScoreCalculatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.ReleasedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.SitemapFileName).HasMaxLength(120);
        builder.Property(state => state.ContentChangedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.IndexNowSubmittedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.SearchEngineCoverageState).HasMaxLength(64);
        builder.Property(state => state.SearchEngineIsIndexed).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(state => state.SearchEngineCheckedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.SearchEngineFirstIndexedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.SearchPerformanceImportedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.ClickDepth).HasColumnType("tinyint");
        builder.Property(state => state.LinksCheckedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.LastCrawledAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.DataQualityFailedSinceDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(state => state.PrunedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(state => state.PruneReason).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength);
        builder.Property(state => state.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(state => state.UrlPath).IsUnique().HasDatabaseName("uq_page_index_states_url_path");
        builder.HasIndex(state => new { state.PageType, state.EntityIdentifier })
            .HasDatabaseName("ix_page_index_states_page_type_entity_identifier");
        builder.HasIndex(state => new { state.State, state.SitemapFileName })
            .HasDatabaseName("ix_page_index_states_state_sitemap_file_name");
        builder.HasIndex(state => new { state.CohortIdentifier, state.SearchEngineIsIndexed })
            .HasDatabaseName("ix_page_index_states_cohort_identifier_search_engine_is_indexed");
        builder.HasIndex(state => state.GameIdentifier).HasDatabaseName("ix_page_index_states_game_identifier");
        builder.HasIndex(state => state.GameUpdateIdentifier).HasDatabaseName("ix_page_index_states_game_update_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(state => state.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_page_index_states_game_identifier");
        builder.HasOne(state => state.Cohort)
            .WithMany()
            .HasForeignKey(state => state.CohortIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_page_index_states_cohort_identifier");
        builder.HasOne<GameUpdate>()
            .WithMany()
            .HasForeignKey(state => state.GameUpdateIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_page_index_states_game_update_identifier");
    }
}
