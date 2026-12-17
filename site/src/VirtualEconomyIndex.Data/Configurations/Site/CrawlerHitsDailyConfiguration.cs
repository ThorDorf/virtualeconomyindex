using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>crawler_hits_daily</c> (data model section 2.4): crawler request aggregates from the access logs.</summary>
internal sealed class CrawlerHitsDailyConfiguration : IEntityTypeConfiguration<CrawlerHitsDaily>
{
    public void Configure(EntityTypeBuilder<CrawlerHitsDaily> builder)
    {
        builder.ToTable("crawler_hits_daily");
        builder.HasKey(hits => new { hits.HitDate, hits.CrawlerName, hits.PageType, hits.StatusCode });

        builder.Property(hits => hits.HitDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(hits => hits.CrawlerName).HasMaxLength(50).ValueGeneratedNever();
        builder.Property(hits => hits.PageType).HasMaxLength(CatalogueColumnTypes.EnumerationLength).ValueGeneratedNever();
        builder.Property(hits => hits.StatusCode).ValueGeneratedNever();
    }
}
