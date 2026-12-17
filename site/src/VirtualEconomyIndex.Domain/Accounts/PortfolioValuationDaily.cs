namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>portfolio_valuation_daily</c> table (data model section 2.5 or 2.6).</summary>
public sealed class PortfolioValuationDaily
{
    public long PortfolioIdentifier { get; set; }

    public DateOnly ValuationDate { get; set; }

    public decimal TotalValue { get; set; }

    public decimal? TotalCost { get; set; }

    public int HoldingCount { get; set; }

    public int PricedHoldingCount { get; set; }
}
