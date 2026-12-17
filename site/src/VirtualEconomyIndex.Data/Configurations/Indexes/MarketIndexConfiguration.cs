using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Configurations.Indexes;

/// <summary>
/// Table <c>indexes</c> (data model section 2.3). Rows are upserted from <c>Indexes:Definitions</c> by
/// <c>MarketplaceConfigurationSyncJob</c>; the migration seeds none.
/// </summary>
internal sealed class MarketIndexConfiguration : IEntityTypeConfiguration<MarketIndex>
{
    public void Configure(EntityTypeBuilder<MarketIndex> builder)
    {
        builder.ToTable("indexes");
        builder.HasKey(index => index.Identifier);

        builder.Property(index => index.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(index => index.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(index => index.Name).HasMaxLength(100).IsRequired();
        builder.Property(index => index.ConfigurationKey).HasMaxLength(80).IsRequired();
        builder.Property(index => index.BaseValue).HasPrecision(18, 4);
        builder.Property(index => index.BaseDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(index => index.Divisor).HasPrecision(30, 10);
        builder.Property(index => index.CurrentValue).HasPrecision(18, 4);
        builder.Property(index => index.PreviousCloseValue).HasPrecision(18, 4);
        builder.Property(index => index.CurrentValueAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(index => index.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();

        builder.HasIndex(index => index.Slug).IsUnique().HasDatabaseName("uq_indexes_slug");
        builder.HasIndex(index => index.ConfigurationKey).IsUnique().HasDatabaseName("uq_indexes_configuration_key");
        builder.HasIndex(index => index.GameIdentifier).HasDatabaseName("ix_indexes_game_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(index => index.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_indexes_game_identifier");
    }
}
