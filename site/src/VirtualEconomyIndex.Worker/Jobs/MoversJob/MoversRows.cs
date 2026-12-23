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
    MoversRules? Rules = null,
    decimal? HighestBuyOrderPrice = null,
    decimal? UnitsTradedPerDay = null)
{
    /// <summary>
    /// The change in a window, or null when it is unknown, too large, its prices do not hold (<see cref="MoverPriceRanges"/>), too
    /// little is traded at the price before the move, or the buy orders do not follow it.
    /// </summary>
    public decimal? ChangeFor(string windowKey) =>
        StoredChangeFor(windowKey) is { } change
            && change > -100m
            && (Rules?.MaximumChangePercent is not { } maximum || (change <= maximum && change >= -100m * maximum / (100m + maximum)))
            && (Ranges is null || IsSteady(windowKey))
            && IsTradedEnough(change)
            && IsConfirmedByBuyOrders(change)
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

    /// <summary>Counted at the lower of the two prices: at a joke price of 50,000 even an item of 300 looks widely traded.</summary>
    private bool IsTradedEnough(decimal change) =>
        Rules?.MinimumDailyTradedValue is not { } minimum
            || UnitsTradedPerDay * Math.Min(Price, MoversRanking.PreviousPrice(Price, change)) >= minimum;

    /// <summary>One trade moves the price of buyers or that of sellers, never both; a real move takes the buy orders at least half of the way.</summary>
    private bool IsConfirmedByBuyOrders(decimal change)
    {
        if (Rules?.SteadyPrices?.ConfirmedByBuyOrdersAbovePercent is not { } limit || Math.Abs(change) <= limit)
        {
            return true;
        }

        var halfway = (Price + MoversRanking.PreviousPrice(Price, change)) / 2m;
        return change > 0m ? HighestBuyOrderPrice >= halfway : HighestBuyOrderPrice <= halfway;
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
