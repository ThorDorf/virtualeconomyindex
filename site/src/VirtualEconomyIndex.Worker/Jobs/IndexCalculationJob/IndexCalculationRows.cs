namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>One <c>indexes</c> row with <c>status</c> <c>Live</c>.</summary>
internal sealed record LiveIndexRow(short Identifier, string Slug, string ConfigurationKey, decimal Divisor);

/// <summary>
/// One current constituent (<c>effective_to_date</c> null) with its prices: the reference price (null when there is none) and the
/// newest two daily closes before the as-of date (null when there is none).
/// </summary>
internal sealed record ConstituentPriceRow(
    int VariantIdentifier,
    decimal Units,
    decimal Weight,
    decimal? ReferencePrice,
    decimal? LatestClosePrice,
    DateOnly? LatestCloseDate,
    decimal? CloseBeforeLatest = null);

/// <summary>The hourly value to store.</summary>
internal sealed record HourlyIndexValue(
    short IndexIdentifier,
    DateTime PeriodStartUtc,
    decimal Value,
    decimal CoveragePercent,
    short ConstituentCount,
    DateTime CalculatedAtUtc);
