namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>What happened to one index in one calculation.</summary>
public enum IndexCalculationOutcomeKind
{
    /// <summary>The value was stored.</summary>
    Published,

    /// <summary>Less than <c>Indexes:MinimumCoveragePercent</c> of the weight had a current reference price; nothing was written.</summary>
    CoverageTooLow,

    /// <summary>A constituent had neither a reference price nor a recent enough daily close; nothing was written.</summary>
    MissingPrice,

    /// <summary>The direct value provider returned no value; nothing was written.</summary>
    NoDirectValue,

    /// <summary>The index has no current constituents and no direct value provider; nothing was written.</summary>
    Skipped,
}

/// <summary>The result of one index in one calculation.</summary>
/// <param name="IndexIdentifier">The <c>indexes</c> row.</param>
/// <param name="Slug">The index slug.</param>
/// <param name="Kind">What happened.</param>
/// <param name="Value">The rounded value; null unless <paramref name="Kind"/> is <see cref="IndexCalculationOutcomeKind.Published"/>.</param>
/// <param name="CoveragePercent">The share of weight with a current reference price, null when the index was skipped.</param>
/// <param name="ConstituentCount">The number of constituents the value was calculated from.</param>
public sealed record IndexCalculationOutcome(
    short IndexIdentifier,
    string Slug,
    IndexCalculationOutcomeKind Kind,
    decimal? Value,
    decimal? CoveragePercent,
    short ConstituentCount);
