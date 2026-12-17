namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>portfolio_holdings</c> table (data model section 2.5 or 2.6).</summary>
public sealed class PortfolioHolding
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long PortfolioIdentifier { get; set; }

    public int VariantIdentifier { get; set; }

    public decimal Quantity { get; set; }

    public decimal? PurchasePrice { get; set; }

    public DateOnly? PurchasedOn { get; set; }

    public HoldingSourceName SourceName { get; set; }

    public string? Note { get; set; }
}
