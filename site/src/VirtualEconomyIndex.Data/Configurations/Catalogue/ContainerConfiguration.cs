using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>containers</c> (data model section 2.1).</summary>
internal sealed class ContainerConfiguration : IEntityTypeConfiguration<Container>
{
    public void Configure(EntityTypeBuilder<Container> builder)
    {
        builder.ToTable("containers");
        builder.HasKey(container => container.Identifier);

        builder.Property(container => container.ContainerType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(container => container.AttributesJson).HasColumnName("attributes").HasColumnType(CatalogueColumnTypes.Json);
        builder.Property(container => container.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(container => container.ItemIdentifier).IsUnique().HasDatabaseName("uq_containers_item_identifier");
        builder.HasIndex(container => container.KeyItemIdentifier).HasDatabaseName("ix_containers_key_item_identifier");

        builder.HasOne(container => container.Item)
            .WithMany()
            .HasForeignKey(container => container.ItemIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_containers_item_identifier");
        builder.HasOne<Item>()
            .WithMany()
            .HasForeignKey(container => container.KeyItemIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_containers_key_item_identifier");
    }
}
