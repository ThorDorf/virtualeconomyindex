using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>games</c> (data model section 2.1) and its seed rows <c>cs2</c> (section 5) and <c>mtg</c>, the unreleased pilot (EXP-044).</summary>
internal sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("games");
        builder.HasKey(game => game.Identifier);

        builder.Property(game => game.Slug).HasMaxLength(32).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(game => game.Name).HasMaxLength(100).IsRequired();
        builder.Property(game => game.ShortName).HasMaxLength(32).IsRequired();
        builder.Property(game => game.SourceGameKey).HasMaxLength(32).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(game => game.EconomyType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(game => game.IsReleased).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(game => game.AttributesJson).HasColumnName("attributes").HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(game => game.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(game => game.Slug).IsUnique().HasDatabaseName("uq_games_slug");
        builder.HasIndex(game => game.NativeCurrencyIdentifier).HasDatabaseName("ix_games_native_currency_identifier");

        builder.HasOne<Currency>()
            .WithMany()
            .HasForeignKey(game => game.NativeCurrencyIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_games_native_currency_identifier");

        builder.HasData(new Game
        {
            Identifier = 1,
            Slug = "cs2",
            Name = "Counter-Strike 2",
            ShortName = "CS2",
            SourceGameKey = "730",
            EconomyType = EconomyType.SteamCommunityMarket,
            NativeCurrencyIdentifier = null,
            IsReleased = true,
            SortOrder = 1,
            AttributesJson = null,
            CreatedAtUtc = CatalogueColumnTypes.SeedCreatedAtUtc,
        },
        new Game
        {
            Identifier = 2,
            Slug = "mtg",
            Name = "Magic: The Gathering",
            ShortName = "Magic",
            SourceGameKey = null,
            EconomyType = EconomyType.TradingCards,
            NativeCurrencyIdentifier = null,
            IsReleased = false,
            SortOrder = 2,
            AttributesJson = null,
            CreatedAtUtc = CatalogueColumnTypes.SeedCreatedAtUtc,
        });
    }
}
