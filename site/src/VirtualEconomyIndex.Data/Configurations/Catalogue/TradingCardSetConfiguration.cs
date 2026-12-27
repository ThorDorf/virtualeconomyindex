using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>trading_card_sets</c>: every card of a set with its price. It is written anew from the source, so it goes with its category.</summary>
internal sealed class TradingCardSetConfiguration : IEntityTypeConfiguration<TradingCardSet>
{
    public void Configure(EntityTypeBuilder<TradingCardSet> builder)
    {
        builder.ToTable("trading_card_sets");
        builder.HasKey(set => set.CategoryIdentifier);

        builder.Property(set => set.CategoryIdentifier).ValueGeneratedNever();
        builder.Property(set => set.Cards).HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(set => set.PricedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(set => set.ReleasedOn).HasColumnType(CatalogueColumnTypes.Date)
            .HasConversion(date => date.ToDateTime(TimeOnly.MinValue), value => DateOnly.FromDateTime(value));
        builder.Property(set => set.EveryVersionPrice).HasPrecision(18, 4);
        builder.Property(set => set.TotalPrice).HasPrecision(18, 4);

        builder.HasOne<ItemCategory>().WithOne().HasForeignKey<TradingCardSet>(set => set.CategoryIdentifier).OnDelete(DeleteBehavior.Cascade);
    }
}
