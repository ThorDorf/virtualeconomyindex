using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>rarities</c> (data model section 2.1).</summary>
internal sealed class RarityConfiguration : IEntityTypeConfiguration<Rarity>
{
    public void Configure(EntityTypeBuilder<Rarity> builder)
    {
        builder.ToTable("rarities");
        builder.HasKey(rarity => rarity.Identifier);

        builder.Property(rarity => rarity.RarityKey).HasMaxLength(32).IsRequired();
        builder.Property(rarity => rarity.Name).HasMaxLength(100).IsRequired();
        builder.Property(rarity => rarity.ColourHex).HasColumnType("char(7)").HasMaxLength(7).IsFixedLength().IsRequired();
        builder.Property(rarity => rarity.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(rarity => new { rarity.GameIdentifier, rarity.RarityKey })
            .IsUnique()
            .HasDatabaseName("uq_rarities_game_identifier_rarity_key");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(rarity => rarity.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_rarities_game_identifier");
    }
}
