using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Configurations.Indexes;

/// <summary>
/// Table <c>market_capitalisation_snapshots</c> (data model section 2.3). <c>scope_identifier</c> names a game, an item
/// class or a category depending on <c>scope_type</c>, so it has no foreign key (convention 4).
/// </summary>
internal sealed class MarketCapitalisationSnapshotConfiguration : IEntityTypeConfiguration<MarketCapitalisationSnapshot>
{
    private const int ScopeTypeLength = 16;

    public void Configure(EntityTypeBuilder<MarketCapitalisationSnapshot> builder)
    {
        builder.ToTable("market_capitalisation_snapshots");
        builder.HasKey(snapshot => new { snapshot.ScopeType, snapshot.ScopeIdentifier, snapshot.SnapshotAtUtc });

        builder.Property(snapshot => snapshot.ScopeType).HasConversion<string>().HasMaxLength(ScopeTypeLength).IsRequired();
        builder.Property(snapshot => snapshot.ScopeIdentifier).ValueGeneratedNever();
        builder.Property(snapshot => snapshot.SnapshotAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(snapshot => snapshot.IsDailyClose).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(snapshot => snapshot.ListedValue).HasPrecision(22, 4);
        builder.Property(snapshot => snapshot.EstimatedCapitalisation).HasPrecision(22, 4);
    }
}
