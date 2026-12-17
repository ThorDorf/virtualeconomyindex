using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>indexation_checks</c> (data model section 2.4): one row per cohort per weekly check.</summary>
internal sealed class IndexationCheckConfiguration : IEntityTypeConfiguration<IndexationCheck>
{
    public void Configure(EntityTypeBuilder<IndexationCheck> builder)
    {
        builder.ToTable("indexation_checks");
        builder.HasKey(check => check.Identifier);

        builder.Property(check => check.CheckDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(check => check.SourceName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(check => check.IndexedShare).HasPrecision(5, 4);
        builder.Property(check => check.CrawledNotIndexedShare).HasPrecision(5, 4);
        builder.Property(check => check.CrawlerErrorShare).HasPrecision(5, 4);
        builder.Property(check => check.PassesLinkGraphCheck).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(check => check.PassesCoreWebVitals).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(check => check.PassesSearchEngineUpdateCheck).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(check => check.PassesAllChecks).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(check => check.Decision).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(check => check.Note).HasMaxLength(500);
        builder.Property(check => check.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(check => new { check.CohortIdentifier, check.CheckDate })
            .IsUnique()
            .HasDatabaseName("uq_indexation_checks_cohort_identifier_check_date");

        builder.HasOne<ReleaseCohort>()
            .WithMany()
            .HasForeignKey(check => check.CohortIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_indexation_checks_cohort_identifier");
    }
}
