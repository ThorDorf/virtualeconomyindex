using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Configurations.SourceHistory;

/// <summary>Table <c>source_price_daily</c> (task DAT-088): imported daily prices, one row per variant, source, day and kind.</summary>
internal sealed class SourcePriceDailyConfiguration : IEntityTypeConfiguration<SourcePriceDaily>
{
    public void Configure(EntityTypeBuilder<SourcePriceDaily> builder)
    {
        builder.ToTable("source_price_daily");
        builder.HasKey(daily => new { daily.VariantIdentifier, daily.SourceName, daily.PriceDate, daily.PriceKind });

        builder.Property(daily => daily.VariantIdentifier).ValueGeneratedNever();
        builder.Property(daily => daily.SourceName).HasMaxLength(50).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(daily => daily.PriceDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(daily => daily.PriceKind).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(daily => daily.PriceAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(daily => daily.CurrencyCode).HasColumnType("char(3)").HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(daily => daily.ImportedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime).IsRequired();

        builder.HasIndex(daily => new { daily.SourceName, daily.PriceDate }).HasDatabaseName("ix_source_price_daily_source_name_price_date");

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(daily => daily.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_source_price_daily_variant_identifier");
    }
}
