using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>container_rarity_odds</c> (data model section 2.1).</summary>
internal sealed class ContainerRarityOddsConfiguration : IEntityTypeConfiguration<ContainerRarityOdds>
{
    public void Configure(EntityTypeBuilder<ContainerRarityOdds> builder)
    {
        builder.ToTable("container_rarity_odds");
        builder.HasKey(odds => new { odds.ContainerIdentifier, odds.RarityIdentifier });

        builder.Property(odds => odds.Probability).HasPrecision(12, 10);
        builder.Property(odds => odds.SourceUrl).HasMaxLength(500).IsRequired();

        builder.HasIndex(odds => odds.RarityIdentifier).HasDatabaseName("ix_container_rarity_odds_rarity_identifier");

        builder.HasOne<Container>()
            .WithMany()
            .HasForeignKey(odds => odds.ContainerIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_container_rarity_odds_container_identifier");
        builder.HasOne<Rarity>()
            .WithMany()
            .HasForeignKey(odds => odds.RarityIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_container_rarity_odds_rarity_identifier");
    }
}
