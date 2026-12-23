using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// One variant that passes the price, marketplace and liquidity filters, with its three change percentages (null when missing).
/// </summary>
public sealed record MoverCandidate(
    short GameIdentifier,
    int VariantIdentifier,
    decimal Price,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    MoverPriceRanges? Ranges = null,
    int? MaximumChangePercent = null)
{
    /// <summary>The change in a window, or null when it is unknown, too large, or its prices do not hold (<see cref="MoverPriceRanges"/>).</summary>
    public decimal? ChangeFor(string windowKey) =>
        StoredChangeFor(windowKey) is { } change
            && (MaximumChangePercent is not { } maximum || (change <= maximum && change >= -100m * maximum / (100m + maximum)))
            && (Ranges is null || IsSteady(windowKey))
                ? change
                : null;

    private bool IsSteady(string windowKey)
    {
        var start = windowKey switch
        {
            MoversWindowKeys.Hours24 => Ranges!.Around24HoursAgo,
            MoversWindowKeys.Days7 => Ranges!.Around7DaysAgo,
            MoversWindowKeys.Days30 => Ranges!.Around30DaysAgo,
            _ => null,
        };
        return Ranges!.Now is { } now && start is not null && (now.Lowest > start.Highest || now.Highest < start.Lowest);
    }

    private decimal? StoredChangeFor(string windowKey) => windowKey switch
    {
        MoversWindowKeys.Hours24 => ChangePercent24Hours,
        MoversWindowKeys.Days7 => ChangePercent7Days,
        MoversWindowKeys.Days30 => ChangePercent30Days,
        _ => throw new ArgumentOutOfRangeException(nameof(windowKey), windowKey, "Unknown movers window."),
    };
}

/// <summary>One ranked row of a snapshot.</summary>
public sealed record MoverEntry(short Position, int VariantIdentifier, decimal Price, decimal PreviousPrice, decimal ChangePercent);

/// <summary>The list of one game, window and direction.</summary>
public sealed record MoversList(short GameIdentifier, string WindowKey, MoversDirection Direction, IReadOnlyList<MoverEntry> Entries);
