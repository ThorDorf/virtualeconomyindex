using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Configurations.Indexes;

/// <summary>
/// Table <c>movers_snapshots</c> (data model section 2.3): only the latest gainers and losers per game and window.
/// <c>window_key</c> and <c>direction</c> are 8 characters long; the unique key uses the shortened name of convention 4.
/// </summary>
internal sealed class MoversSnapshotConfiguration : IEntityTypeConfiguration<MoversSnapshot>
{
    private const int WindowKeyLength = 8;
    private const int DirectionLength = 8;

    public void Configure(EntityTypeBuilder<MoversSnapshot> builder)
    {
        builder.ToTable("movers_snapshots");
        builder.HasKey(snapshot => snapshot.Identifier);

        builder.Property(snapshot => snapshot.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(snapshot => snapshot.WindowKey).HasMaxLength(WindowKeyLength).IsRequired();
        builder.Property(snapshot => snapshot.Direction).HasConversion<string>().HasMaxLength(DirectionLength).IsRequired();
        builder.Property(snapshot => snapshot.Position).HasColumnName("position");
        builder.Property(snapshot => snapshot.Price).HasPrecision(18, 4);
        builder.Property(snapshot => snapshot.PreviousPrice).HasPrecision(18, 4);
        builder.Property(snapshot => snapshot.ChangePercent).HasPrecision(9, 4);
        builder.Property(snapshot => snapshot.CalculatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(snapshot => new { snapshot.GameIdentifier, snapshot.WindowKey, snapshot.Direction, snapshot.Position })
            .IsUnique()
            .HasDatabaseName("uq_movers_snapshots_game_window_direction_position");
        builder.HasIndex(snapshot => snapshot.VariantIdentifier).HasDatabaseName("ix_movers_snapshots_variant_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(snapshot => snapshot.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_movers_snapshots_game_identifier");
        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(snapshot => snapshot.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_movers_snapshots_variant_identifier");
    }
}
