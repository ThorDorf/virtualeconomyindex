namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>
/// The demand score of search playbook section 2.4 (task ING-041). No calculator for it exists in the Domain project, so the
/// formula is this pure static class: <c>0.40 × volume percentile + 0.25 × listing percentile + 0.20 × price percentile +
/// 0.15 × recency</c>, the weights coming from <c>DemandScore:Weights</c>.
/// </summary>
public static class DemandScoreFormula
{
    /// <summary>Decimal places of the stored score (<c>DECIMAL(7,6)</c>).</summary>
    public const int Scale = 6;

    /// <summary>The weighted sum of three percentiles (0 to 1) and the recency flag, rounded to six decimals.</summary>
    public static decimal Calculate(
        decimal volumePercentile,
        decimal listingPercentile,
        decimal pricePercentile,
        bool isRecent,
        DemandScoreWeights weights)
    {
        ArgumentNullException.ThrowIfNull(weights);

        var score = (weights.TradingVolume * volumePercentile)
            + (weights.ListingCount * listingPercentile)
            + (weights.MedianPrice * pricePercentile)
            + (isRecent ? weights.Recency : 0m);
        return Math.Round(Math.Clamp(score, 0m, 1m), Scale, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The percentile rank of every value: its rank divided by the count, where tied values share the higher rank (the number of
    /// values that are less than or equal to it). An empty input gives an empty result.
    /// </summary>
    public static IReadOnlyDictionary<int, decimal> PercentileRanks(IReadOnlyDictionary<int, decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var result = new Dictionary<int, decimal>(values.Count);
        if (values.Count == 0)
        {
            return result;
        }

        var sorted = values.Values.Order().ToArray();
        var count = (decimal)sorted.Length;
        var highestRank = new Dictionary<decimal, int>();
        for (var index = 0; index < sorted.Length; index++)
        {
            highestRank[sorted[index]] = index + 1;
        }

        foreach (var (key, value) in values)
        {
            result[key] = highestRank[value] / count;
        }

        return result;
    }

    /// <summary>Released within the last <paramref name="recencyDays"/> days, counting the boundary day and today; a future date is not recent.</summary>
    public static bool IsRecent(DateOnly? releasedOn, DateOnly today, int recencyDays) =>
        releasedOn is { } released && released <= today && released >= today.AddDays(-recencyDays);
}
