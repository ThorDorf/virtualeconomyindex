using System.Globalization;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>What happened to the daily row of one index and day.</summary>
public enum IndexCloseKind
{
    /// <summary>The close passed the quality gate and was stored as final.</summary>
    Final,

    /// <summary>The close failed the quality gate and was stored as provisional (<c>is_final</c> 0).</summary>
    Provisional,

    /// <summary>The stored row was already final and was left as it is.</summary>
    AlreadyFinal,

    /// <summary>
    /// The stored provisional row was left as it is, because the constituents already changed at this close (a removal or a
    /// rebalance); recalculating it from the new constituents would not repeat the first calculation.
    /// </summary>
    ProvisionalKept,

    /// <summary>No close exists for the day: the index is a draft, has no constituents yet, or the day is before its base date.</summary>
    NoClose,
}

/// <summary>What happened to the constituents of one index after its close.</summary>
public enum IndexConstituentChangeKind
{
    /// <summary>Nothing changed.</summary>
    None,

    /// <summary>Constituents without a reference price for too long were removed and the rest rescaled.</summary>
    Removed,

    /// <summary>The constituents were replaced on the rebalance day.</summary>
    Rebalanced,

    /// <summary>The index got its first constituents and became <c>Live</c>.</summary>
    FirstConstitution,
}

/// <summary>The quality gate of one close (<c>Distribution:QualityGate</c>).</summary>
/// <param name="PricedConstituentPercent">Constituents with a reference price at the close, in percent of all (100 for a direct value).</param>
/// <param name="LiveMarketplaceCount">Marketplaces with a summary seen within <c>Freshness:StaleAfterMinutes</c> of the close.</param>
/// <param name="ChangePercent">The change against the previous final close in percent; null when there is none.</param>
/// <param name="Passed">True when all three keys are met.</param>
public sealed record IndexQualityGateResult(decimal PricedConstituentPercent, int LiveMarketplaceCount, decimal? ChangePercent, bool Passed);

/// <summary>The result of <see cref="IndexDailyCloseCalculator.CloseDayAsync"/> for one index and day.</summary>
/// <param name="IndexIdentifier">The <c>indexes</c> row.</param>
/// <param name="Slug">The index slug.</param>
/// <param name="Day">The day that was closed.</param>
/// <param name="Kind">What happened to the daily row.</param>
/// <param name="CloseValue">The close (the stored one when it was kept); null for <see cref="IndexCloseKind.NoClose"/>.</param>
/// <param name="Gate">The gate of a newly calculated close; null for <see cref="IndexCloseKind.AlreadyFinal"/>, <see cref="IndexCloseKind.ProvisionalKept"/> and <see cref="IndexCloseKind.NoClose"/>.</param>
/// <param name="ConstituentChange">What happened to the constituents (a rebalance after a removal on the same day is <see cref="IndexConstituentChangeKind.Rebalanced"/>).</param>
/// <param name="RemovedCount">The number of constituents removed for a missing price.</param>
public sealed record IndexCloseResult(
    short IndexIdentifier,
    string Slug,
    DateOnly Day,
    IndexCloseKind Kind,
    decimal? CloseValue,
    IndexQualityGateResult? Gate,
    IndexConstituentChangeKind ConstituentChange,
    int RemovedCount)
{
    /// <summary>One short text: slug, kind, close, change, gate and constituent change.</summary>
    public string Describe()
    {
        var text = string.Create(CultureInfo.InvariantCulture, $"{Slug} {Kind}");
        if (CloseValue is { } close)
        {
            text += string.Create(CultureInfo.InvariantCulture, $" {close}");
        }

        if (Gate is { } gate)
        {
            text += gate.ChangePercent is { } change
                ? string.Create(CultureInfo.InvariantCulture, $" change {change}%")
                : " change none";
            text += string.Create(
                CultureInfo.InvariantCulture,
                $" gate {(gate.Passed ? "passed" : "failed")} (priced {gate.PricedConstituentPercent}%, {gate.LiveMarketplaceCount} marketplaces)");
        }

        if (RemovedCount > 0)
        {
            text += string.Create(CultureInfo.InvariantCulture, $" removed {RemovedCount}");
        }

        if (ConstituentChange is IndexConstituentChangeKind.Rebalanced or IndexConstituentChangeKind.FirstConstitution)
        {
            text += $" {ConstituentChange}";
        }

        return text;
    }
}
