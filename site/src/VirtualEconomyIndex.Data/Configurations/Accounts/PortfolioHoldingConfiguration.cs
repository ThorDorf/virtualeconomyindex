using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>portfolio_holdings</c> (data model section 2.5). The cascade from the portfolio is declared by
/// <see cref="PortfolioConfiguration"/>.
/// </summary>
internal sealed class PortfolioHoldingConfiguration : IEntityTypeConfiguration<PortfolioHolding>
{
    public void Configure(EntityTypeBuilder<PortfolioHolding> builder)
    {
        builder.ToTable("portfolio_holdings");
        builder.HasKey(holding => holding.Identifier);

        builder.Property(holding => holding.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(holding => holding.PurchasedOn).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(holding => holding.SourceName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(holding => holding.Note).HasMaxLength(200);

        builder.HasIndex(holding => holding.PortfolioIdentifier).HasDatabaseName("ix_portfolio_holdings_portfolio_identifier");
        builder.HasIndex(holding => holding.VariantIdentifier).HasDatabaseName("ix_portfolio_holdings_variant_identifier");

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(holding => holding.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_portfolio_holdings_variant_identifier");
    }
}
