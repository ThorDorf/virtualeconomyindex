using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>container_contents</c> (data model section 2.1).</summary>
internal sealed class ContainerContentConfiguration : IEntityTypeConfiguration<ContainerContent>
{
    public void Configure(EntityTypeBuilder<ContainerContent> builder)
    {
        builder.ToTable("container_contents");
        builder.HasKey(content => new { content.ContainerIdentifier, content.ItemIdentifier });

        builder.Property(content => content.IsSpecialItem).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(content => content.DropProbability).HasPrecision(12, 10);

        builder.HasIndex(content => content.ItemIdentifier).HasDatabaseName("ix_container_contents_item_identifier");
        builder.HasIndex(content => content.RarityIdentifier).HasDatabaseName("ix_container_contents_rarity_identifier");

        builder.HasOne<Container>()
            .WithMany(container => container.Contents)
            .HasForeignKey(content => content.ContainerIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_container_contents_container_identifier");
        builder.HasOne(content => content.Item)
            .WithMany()
            .HasForeignKey(content => content.ItemIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_container_contents_item_identifier");
        builder.HasOne<Rarity>()
            .WithMany()
            .HasForeignKey(content => content.RarityIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_container_contents_rarity_identifier");
    }
}
