using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>trade_offer_items</c>: the offers of the game "Trade offer" and the votes of its visitors.</summary>
internal sealed class TradeOfferItemConfiguration : IEntityTypeConfiguration<TradeOfferItem>
{
    public void Configure(EntityTypeBuilder<TradeOfferItem> builder)
    {
        builder.ToTable("trade_offer_items");
        builder.HasKey(item => new { item.RoundIdentifier, item.Position, item.IsReceived, item.Slot });

        builder.Property(item => item.RoundIdentifier).ValueGeneratedNever();
        builder.Property(item => item.Position).ValueGeneratedNever();
        builder.Property(item => item.IsReceived).ValueGeneratedNever();
        builder.Property(item => item.Slot).ValueGeneratedNever();
        builder.Property(item => item.Price).HasPrecision(18, 4);

        builder.HasOne<ItemVariant>().WithMany().HasForeignKey(item => item.VariantIdentifier).OnDelete(DeleteBehavior.Restrict);
    }
}
