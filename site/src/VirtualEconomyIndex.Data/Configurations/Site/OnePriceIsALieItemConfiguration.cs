using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>one_price_is_a_lie_items</c>: the questions of the game "One price is a lie" and the votes of its visitors.</summary>
internal sealed class OnePriceIsALieItemConfiguration : IEntityTypeConfiguration<OnePriceIsALieItem>
{
    public void Configure(EntityTypeBuilder<OnePriceIsALieItem> builder)
    {
        builder.ToTable("one_price_is_a_lie_items");
        builder.HasKey(item => new { item.RoundIdentifier, item.Position, item.Slot });

        builder.Property(item => item.RoundIdentifier).ValueGeneratedNever();
        builder.Property(item => item.Position).ValueGeneratedNever();
        builder.Property(item => item.Slot).ValueGeneratedNever();
        builder.Property(item => item.Price).HasPrecision(18, 4);
        builder.Property(item => item.ShownPrice).HasPrecision(18, 4);

        builder.HasOne<ItemVariant>().WithMany().HasForeignKey(item => item.VariantIdentifier).OnDelete(DeleteBehavior.Restrict);
    }
}
