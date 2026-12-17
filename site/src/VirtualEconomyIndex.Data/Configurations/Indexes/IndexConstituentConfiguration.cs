using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Configurations.Indexes;

/// <summary>Table <c>index_constituents</c> (data model section 2.3): the variants of an index per rebalance.</summary>
internal sealed class IndexConstituentConfiguration : IEntityTypeConfiguration<IndexConstituent>
{
    public void Configure(EntityTypeBuilder<IndexConstituent> builder)
    {
        builder.ToTable("index_constituents");
        builder.HasKey(constituent => new { constituent.IndexIdentifier, constituent.EffectiveFromDate, constituent.VariantIdentifier });

        builder.Property(constituent => constituent.IndexIdentifier).ValueGeneratedNever();
        builder.Property(constituent => constituent.EffectiveFromDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(constituent => constituent.VariantIdentifier).ValueGeneratedNever();
        builder.Property(constituent => constituent.EffectiveToDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(constituent => constituent.Units).HasPrecision(24, 10);
        builder.Property(constituent => constituent.Weight).HasPrecision(12, 10);
        builder.Property(constituent => constituent.Position).HasColumnName("position");

        builder.HasIndex(constituent => new { constituent.IndexIdentifier, constituent.EffectiveToDate })
            .HasDatabaseName("ix_index_constituents_index_identifier_effective_to_date");
        builder.HasIndex(constituent => constituent.VariantIdentifier).HasDatabaseName("ix_index_constituents_variant_identifier");

        builder.HasOne(constituent => constituent.Index)
            .WithMany(index => index.Constituents)
            .HasForeignKey(constituent => constituent.IndexIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_index_constituents_index_identifier");
        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(constituent => constituent.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_index_constituents_variant_identifier");
    }
}
