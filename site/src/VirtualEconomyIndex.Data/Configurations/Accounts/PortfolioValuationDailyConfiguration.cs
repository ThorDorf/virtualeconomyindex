using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>portfolio_valuation_daily</c> (data model section 2.5): the value of a portfolio per day.</summary>
internal sealed class PortfolioValuationDailyConfiguration : IEntityTypeConfiguration<PortfolioValuationDaily>
{
    public void Configure(EntityTypeBuilder<PortfolioValuationDaily> builder)
    {
        builder.ToTable("portfolio_valuation_daily");
        builder.HasKey(valuation => new { valuation.PortfolioIdentifier, valuation.ValuationDate });

        builder.Property(valuation => valuation.PortfolioIdentifier).ValueGeneratedNever();
        builder.Property(valuation => valuation.ValuationDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(valuation => valuation.TotalValue).HasPrecision(AccountColumnTypes.TotalPrecision, AccountColumnTypes.MoneyScale);
        builder.Property(valuation => valuation.TotalCost).HasPrecision(AccountColumnTypes.TotalPrecision, AccountColumnTypes.MoneyScale);

        builder.HasOne<Portfolio>()
            .WithMany()
            .HasForeignKey(valuation => valuation.PortfolioIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_portfolio_valuation_daily_portfolio_identifier");
    }
}
