using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>this_or_that_pairs</c>: the questions of the game "This or that" and the votes of its visitors.</summary>
internal sealed class ThisOrThatPairConfiguration : IEntityTypeConfiguration<ThisOrThatPair>
{
    public void Configure(EntityTypeBuilder<ThisOrThatPair> builder)
    {
        builder.ToTable("this_or_that_pairs");
        builder.HasKey(pair => new { pair.RoundIdentifier, pair.Position });

        builder.Property(pair => pair.RoundIdentifier).ValueGeneratedNever();
        builder.Property(pair => pair.Position).ValueGeneratedNever();
        builder.Property(pair => pair.FirstPrice).HasPrecision(18, 4);
        builder.Property(pair => pair.SecondPrice).HasPrecision(18, 4);
        builder.Property(pair => pair.SalesUntil).HasColumnType(CatalogueColumnTypes.Date);

        builder.HasOne<ItemVariant>().WithMany().HasForeignKey(pair => pair.FirstVariantIdentifier).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ItemVariant>().WithMany().HasForeignKey(pair => pair.SecondVariantIdentifier).OnDelete(DeleteBehavior.Restrict);
    }
}
