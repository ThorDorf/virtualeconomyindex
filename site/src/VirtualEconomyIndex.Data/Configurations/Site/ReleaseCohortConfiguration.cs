using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>release_cohorts</c> (data model section 2.4): the five gated release cohorts of SEO-2 and cohort 90 of the Magic pilot (EXP-044), seeded here.</summary>
internal sealed class ReleaseCohortConfiguration : IEntityTypeConfiguration<ReleaseCohort>
{
    public void Configure(EntityTypeBuilder<ReleaseCohort> builder)
    {
        builder.ToTable("release_cohorts");
        builder.HasKey(cohort => cohort.Identifier);

        builder.Property(cohort => cohort.Identifier).ValueGeneratedNever();
        builder.Property(cohort => cohort.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(cohort => cohort.OpenedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(cohort => cohort.IndexedShare).HasPrecision(5, 4);
        builder.Property(cohort => cohort.ShareCheckedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(cohort => cohort.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(cohort => cohort.CohortNumber).IsUnique().HasDatabaseName("uq_release_cohorts_cohort_number");

        builder.HasData(
            Seed(1, 300),
            Seed(2, 1500),
            Seed(3, 5000),
            Seed(4, 10000),
            Seed(5, 20000),
            Seed(90, 500));
    }

    private static ReleaseCohort Seed(short cohortNumber, int sizeLimit)
    {
        return new ReleaseCohort
        {
            Identifier = cohortNumber,
            CohortNumber = cohortNumber,
            SizeLimit = sizeLimit,
            Status = ReleaseCohortStatus.Planned,
            PageCount = 0,
            IndexedPageCount = 0,
            IndexedShare = 0m,
            CreatedAtUtc = CatalogueColumnTypes.SeedCreatedAtUtc,
        };
    }
}
