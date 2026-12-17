using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>watchlist_items</c> (data model section 2.5): one watchlist entry, pointing at exactly one item, variant or
/// index. The cascade from the watchlist is declared by <see cref="WatchlistConfiguration"/>.
/// </summary>
internal sealed class WatchlistItemConfiguration : IEntityTypeConfiguration<WatchlistItem>
{
    public void Configure(EntityTypeBuilder<WatchlistItem> builder)
    {
        builder.ToTable(
            "watchlist_items",
            table => table.HasCheckConstraint(
                "ck_watchlist_items_exactly_one_target",
                "((item_identifier IS NOT NULL) + (variant_identifier IS NOT NULL) + (index_identifier IS NOT NULL)) = 1"));
        builder.HasKey(entry => entry.Identifier);

        builder.Property(entry => entry.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(entry => entry.AddedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(entry => entry.Note).HasMaxLength(200);

        builder.HasIndex(entry => new { entry.WatchlistIdentifier, entry.ItemIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_watchlist_items_watchlist_identifier_item_identifier");
        builder.HasIndex(entry => new { entry.WatchlistIdentifier, entry.VariantIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_watchlist_items_watchlist_identifier_variant_identifier");
        builder.HasIndex(entry => new { entry.WatchlistIdentifier, entry.IndexIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_watchlist_items_watchlist_identifier_index_identifier");
        builder.HasIndex(entry => entry.ItemIdentifier).HasDatabaseName("ix_watchlist_items_item_identifier");
        builder.HasIndex(entry => entry.VariantIdentifier).HasDatabaseName("ix_watchlist_items_variant_identifier");
        builder.HasIndex(entry => entry.IndexIdentifier).HasDatabaseName("ix_watchlist_items_index_identifier");

        builder.HasOne<Item>()
            .WithMany()
            .HasForeignKey(entry => entry.ItemIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_watchlist_items_item_identifier");
        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(entry => entry.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_watchlist_items_variant_identifier");
        builder.HasOne<MarketIndex>()
            .WithMany()
            .HasForeignKey(entry => entry.IndexIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_watchlist_items_index_identifier");
    }
}
