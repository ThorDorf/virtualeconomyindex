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
    decimal? ChangePercent30Days)
{
    public decimal? ChangeFor(string windowKey) => windowKey switch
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
