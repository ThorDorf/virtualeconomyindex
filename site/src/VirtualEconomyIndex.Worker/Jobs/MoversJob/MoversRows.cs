using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>One row of <c>reference_prices</c> with a price: what the movers filters and ranking need.</summary>
public sealed record MoversCandidate(
    int VariantIdentifier,
    decimal Price,
    int MarketplaceCount,
    int? LiquidityScore,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days)
{
    /// <summary>The change column of a window, or null when the window key is not one of <see cref="MoversWindowKeys"/>.</summary>
    public decimal? ChangeFor(string windowKey) => windowKey switch
    {
        MoversWindowKeys.Hours24 => ChangePercent24Hours,
        MoversWindowKeys.Days7 => ChangePercent7Days,
        MoversWindowKeys.Days30 => ChangePercent30Days,
        _ => null,
    };
}

/// <summary>One ranked entry of a snapshot to store; <c>position</c> counts from 1.</summary>
public sealed record MoversEntry(short Position, int VariantIdentifier, decimal Price, decimal PreviousPrice, decimal ChangePercent);
