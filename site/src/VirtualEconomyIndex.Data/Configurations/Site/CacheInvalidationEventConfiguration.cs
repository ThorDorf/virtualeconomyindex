using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>cache_invalidation_events</c> (data model section 2.6): tags purged after a cache invalidation.</summary>
internal sealed class CacheInvalidationEventConfiguration : IEntityTypeConfiguration<CacheInvalidationEvent>
{
    public void Configure(EntityTypeBuilder<CacheInvalidationEvent> builder)
    {
        builder.ToTable("cache_invalidation_events");
        builder.HasKey(invalidation => invalidation.Identifier);

        builder.Property(invalidation => invalidation.Tag).HasMaxLength(100).IsRequired();
        builder.Property(invalidation => invalidation.PurgesEdge).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(invalidation => invalidation.EdgePurgedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(invalidation => invalidation.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
    }
}
