using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>inventory_imports</c> (data model section 2.5): a queued or finished read of one public Steam inventory.
/// The index on Steam identifier, game and request time has the shortened name of convention 4.
/// </summary>
internal sealed class InventoryImportConfiguration : IEntityTypeConfiguration<InventoryImport>
{
    public void Configure(EntityTypeBuilder<InventoryImport> builder)
    {
        builder.ToTable("inventory_imports");
        builder.HasKey(import => import.Identifier);

        builder.Property(import => import.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(import => import.SteamIdentifier).HasMaxLength(20).IsRequired();
        builder.Property(import => import.ResultToken).HasColumnType(AccountColumnTypes.Token).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(import => import.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(import => import.RequestedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(import => import.CompletedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(import => import.TotalValue).HasPrecision(AccountColumnTypes.TotalPrecision, AccountColumnTypes.MoneyScale);
        builder.Property(import => import.ResultJson).HasColumnName("result").HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(import => import.RequesterAddressHash).HasColumnType(AccountColumnTypes.Hash).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(import => import.ExpiresAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(import => import.ResultToken).IsUnique().HasDatabaseName("uq_inventory_imports_result_token");
        builder.HasIndex(import => new { import.SteamIdentifier, import.GameIdentifier, import.RequestedAtUtc })
            .HasDatabaseName("ix_inventory_imports_steam_game_requested");
        builder.HasIndex(import => new { import.Status, import.RequestedAtUtc }).HasDatabaseName("ix_inventory_imports_status_requested_at_utc");
        builder.HasIndex(import => import.ExpiresAtUtc).HasDatabaseName("ix_inventory_imports_expires_at_utc");
        builder.HasIndex(import => import.GameIdentifier).HasDatabaseName("ix_inventory_imports_game_identifier");
        builder.HasIndex(import => import.UserIdentifier).HasDatabaseName("ix_inventory_imports_user_identifier");
        builder.HasIndex(import => import.PortfolioIdentifier).HasDatabaseName("ix_inventory_imports_portfolio_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(import => import.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_inventory_imports_game_identifier");
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(import => import.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_inventory_imports_user_identifier");
        builder.HasOne<Portfolio>()
            .WithMany()
            .HasForeignKey(import => import.PortfolioIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_inventory_imports_portfolio_identifier");
    }
}
