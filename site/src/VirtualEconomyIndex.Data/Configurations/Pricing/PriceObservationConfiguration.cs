using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>price_observations</c> (data model sections 2.2 and 3): a plain, unpartitioned InnoDB table (TECH-3) with
/// no foreign keys, whose integrity the ingestion pipeline enforces. The time index serves the retention delete.
/// </summary>
internal sealed class PriceObservationConfiguration : IEntityTypeConfiguration<PriceObservation>
{
    public void Configure(EntityTypeBuilder<PriceObservation> builder)
    {
        builder.ToTable("price_observations");
        builder.HasKey(observation => new { observation.VariantIdentifier, observation.MarketplaceIdentifier, observation.ObservedAtUtc });

        builder.Property(observation => observation.VariantIdentifier).ValueGeneratedNever();
        builder.Property(observation => observation.MarketplaceIdentifier).ValueGeneratedNever();
        builder.Property(observation => observation.ObservedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(observation => observation.Price).HasPrecision(18, 4);

        builder.HasIndex(observation => observation.ObservedAtUtc).HasDatabaseName("ix_price_observations_observed_at_utc");
    }
}
