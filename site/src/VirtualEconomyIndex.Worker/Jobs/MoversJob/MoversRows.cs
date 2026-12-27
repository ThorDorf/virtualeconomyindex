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
    decimal? UnitsTradedPerDay = null,
    decimal? LowestPrice = null)
{
    /// <summary>
    /// The change in a window, or null when it is unknown, too large, its prices do not hold (<see cref="MoverPriceRanges"/>), too
    /// little is traded at the price before the move, it started from an odd price, or the buy orders or the offers do not follow it.
    /// </summary>
    public decimal? ChangeFor(string windowKey) =>
        StoredChangeFor(windowKey) is { } change
            && change > -100m
            && (Rules?.MaximumChangePercent is not { } maximum || (change <= maximum && change >= -100m * maximum / (100m + maximum)))
            && (Ranges is null || IsSteady(windowKey))
            && (Ranges is null || windowKey != MoversWindowKeys.Hours24 || StartsFromTypicalPrice(change))
            && IsTradedEnough(change)
            && IsConfirmedByBuyOrders(change)
            && IsConfirmedByOffers(windowKey, change)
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

    /// <summary>
    /// The usual price of the days before the 24 hour window lies on the side the move started from. The longer windows need no such check:
    /// <see cref="IsSteady"/> compares several daily closes there. Not the price of a week ago, or a real fall after a slow rise is lost.
    /// </summary>
    private bool StartsFromTypicalPrice(decimal change)
    {
        var halfway = (Price + MoversRanking.PreviousPrice(Price, change)) / 2m;
        return change > 0m ? Ranges!.TypicalBeforeDayStart <= halfway : Ranges!.TypicalBeforeDayStart >= halfway;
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

    /// <summary>
    /// The cheapest offer has risen at least half of the way, and the price of the longer window lies on the side the move started from:
    /// the end of an odd price that stood for a day is no fall, and the other way round no rise.
    /// </summary>
    private bool IsConfirmedByOffers(string windowKey, decimal change)
    {
        if (Rules?.ConfirmedByOffersAbovePercent is not { } limit || Math.Abs(change) <= limit)
        {
            return true;
        }

        var halfway = (Price + MoversRanking.PreviousPrice(Price, change)) / 2m;
        if (change > 0m && !(LowestPrice >= halfway))
        {
            return false;
        }

        if (windowKey == MoversWindowKeys.Days30)
        {
            return true;
        }

        var longerChange = windowKey == MoversWindowKeys.Hours24 ? ChangePercent7Days : ChangePercent30Days;
        return longerChange is { } longer && longer > -100m
            && MoversRanking.PreviousPrice(Price, longer) is var olderPrice
            && (change > 0m ? olderPrice <= halfway : olderPrice >= halfway);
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
