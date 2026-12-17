using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>portfolios</c> (data model section 2.5). The database defaults of the two flags exist for SQL written by
/// hand; Entity Framework Core always writes the property value.
/// </summary>
internal sealed class PortfolioConfiguration : IEntityTypeConfiguration<Portfolio>
{
    public void Configure(EntityTypeBuilder<Portfolio> builder)
    {
        builder.ToTable("portfolios");
        builder.HasKey(portfolio => portfolio.Identifier);

        builder.Property(portfolio => portfolio.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(portfolio => portfolio.Name).HasMaxLength(60).IsRequired();
        builder.Property(portfolio => portfolio.DisplayCurrencyCode).HasMaxLength(10).IsRequired();
        builder.Property(portfolio => portfolio.SteamIdentifier).HasMaxLength(20);
        builder.Property(portfolio => portfolio.LastImportRequestedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(portfolio => portfolio.IsShareEnabled).HasColumnType(CatalogueColumnTypes.Boolean).HasDefaultValue(false).ValueGeneratedNever();
        builder.Property(portfolio => portfolio.ShareToken).HasColumnType(AccountColumnTypes.Token).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(portfolio => portfolio.IsSteamNameShown).HasColumnType(CatalogueColumnTypes.Boolean).HasDefaultValue(false).ValueGeneratedNever();
        builder.Property(portfolio => portfolio.ShareCardSnapshotJson).HasColumnName("share_card_snapshot").HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(portfolio => portfolio.ShareCardCreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(portfolio => portfolio.UserIdentifier).HasDatabaseName("ix_portfolios_user_identifier");
        builder.HasIndex(portfolio => portfolio.SteamIdentifier).HasDatabaseName("ix_portfolios_steam_identifier");
        builder.HasIndex(portfolio => portfolio.ShareToken).IsUnique().HasDatabaseName("uq_portfolios_share_token");
        builder.HasIndex(portfolio => portfolio.GameIdentifier).HasDatabaseName("ix_portfolios_game_identifier");
        builder.HasIndex(portfolio => portfolio.LastInventoryImportIdentifier).HasDatabaseName("ix_portfolios_last_inventory_import_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(portfolio => portfolio.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_portfolios_user_identifier");
        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(portfolio => portfolio.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_portfolios_game_identifier");
        builder.HasOne<InventoryImport>()
            .WithMany()
            .HasForeignKey(portfolio => portfolio.LastInventoryImportIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_portfolios_last_inventory_import_identifier");
        builder.HasMany(portfolio => portfolio.Holdings)
            .WithOne()
            .HasForeignKey(holding => holding.PortfolioIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_portfolio_holdings_portfolio_identifier");
    }
}
