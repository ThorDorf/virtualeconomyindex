using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>watchlists</c> (data model section 2.5).</summary>
internal sealed class WatchlistConfiguration : IEntityTypeConfiguration<Watchlist>
{
    public void Configure(EntityTypeBuilder<Watchlist> builder)
    {
        builder.ToTable("watchlists");
        builder.HasKey(watchlist => watchlist.Identifier);

        builder.Property(watchlist => watchlist.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(watchlist => watchlist.Name).HasMaxLength(60).IsRequired();
        builder.Property(watchlist => watchlist.IsDefault).HasColumnType(CatalogueColumnTypes.Boolean);

        builder.Property(watchlist => watchlist.MoveEmailsSinceUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(watchlist => watchlist.LastMoveEmailAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(watchlist => watchlist.UserIdentifier).HasDatabaseName("ix_watchlists_user_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(watchlist => watchlist.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_watchlists_user_identifier");
        builder.HasMany(watchlist => watchlist.Items)
            .WithOne()
            .HasForeignKey(item => item.WatchlistIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_watchlist_items_watchlist_identifier");
    }
}
