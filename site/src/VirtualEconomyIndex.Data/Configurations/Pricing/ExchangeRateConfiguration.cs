using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>Table <c>exchange_rates</c> (data model section 2.2): units of a currency per United States dollar, per day.</summary>
internal sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("exchange_rates");
        builder.HasKey(rate => new { rate.CurrencyIdentifier, rate.RateDate });

        builder.Property(rate => rate.CurrencyIdentifier).ValueGeneratedNever();
        builder.Property(rate => rate.RateDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(rate => rate.UnitsPerUnitedStatesDollar).HasPrecision(18, 8);
        builder.Property(rate => rate.SourceName).HasMaxLength(50).IsRequired();
        builder.Property(rate => rate.ImportedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasOne(rate => rate.Currency)
            .WithMany()
            .HasForeignKey(rate => rate.CurrencyIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_exchange_rates_currency_identifier");
    }
}
